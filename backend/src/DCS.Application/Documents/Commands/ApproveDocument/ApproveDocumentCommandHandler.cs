using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Documents;
using DCS.Application.Interfaces;
using DCS.Domain;
using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Exceptions;
using DCS.Domain.Interfaces.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DCS.Application.Documents.Commands.ApproveDocument;

public class ApproveDocumentCommandHandler : IRequestHandler<ApproveDocumentCommand, WorkflowActionResultDto>
{
    private readonly IDocumentRepository        _documents;
    private readonly IDocumentVersionRepository _versions;
    private readonly IWorkflowRepository        _workflow;
    private readonly IUserRepository            _users;
    private readonly ICurrentUserService        _currentUser;
    private readonly INotificationService       _notifications;
    private readonly WorkflowStepEvaluator      _evaluator;
    private readonly ILogger<ApproveDocumentCommandHandler> _log;
    private readonly IUnitOfWork               _uow;
 
    public ApproveDocumentCommandHandler(
        IDocumentRepository documents,
        IDocumentVersionRepository versions,
        IWorkflowRepository workflow,
        IUserRepository users,
        ICurrentUserService currentUser,
        INotificationService notifications,
        WorkflowStepEvaluator evaluator,
        ILogger<ApproveDocumentCommandHandler> log,
        IUnitOfWork uow)
    {
        _documents     = documents;
        _versions      = versions;
        _workflow      = workflow;
        _users         = users;
        _currentUser   = currentUser;
        _notifications = notifications;
        _evaluator     = evaluator;
        _log           = log;
        _uow           = uow;
    }

    public async Task<WorkflowActionResultDto> Handle(ApproveDocumentCommand request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct)
                       ?? throw new NotFoundException("Document", request.DocumentId);

        var version = await _versions.GetByIdAsync(request.VersionId, ct)
                      ?? throw new NotFoundException("DocumentVersion", request.VersionId);

        if (version.State != DocumentState.InReview)
            throw new DomainException("Document version is not currently In Review.");

        var workflowInstance = await _workflow.GetActiveInstanceForVersionAsync(version.Id, ct)
                               ?? throw new DomainException("No active workflow instance found.");

        var instanceWithSteps = await _workflow.GetInstanceWithStepsAsync(workflowInstance.Id, ct)!;
        var stepInstance = await _workflow.GetActiveStepInstanceAsync(workflowInstance.Id, ct)
                          ?? throw new DomainException("No active workflow step found.");

        // Load the template to get step definitions
        var template = await _workflow.GetTemplateWithStepsAsync(workflowInstance.TemplateId, ct)
                       ?? throw new DomainException("Workflow template not found.");

        var currentStepDef = template.Steps.FirstOrDefault(s => s.StepOrder == stepInstance.StepOrder)
                             ?? throw new DomainException("Current step definition not found.");

        // Check caller has required role (check permissions OR direct role membership)
        var userId = _currentUser.UserId;
        if (userId == Guid.Empty)
        {
            _log.LogWarning("Approval failed: current user identity not resolved.");
            throw new UnauthorizedAccessException("Your user identity could not be resolved. Please ensure you are logged in.");
        }

        var permissions = await GetPermissionsAsync(ct);
        bool hasRoleByPermission = HasRequiredRole(permissions);
        bool hasRoleByMembership = await _users.UserHasRoleAsync(userId, currentStepDef.RequiredRoleId, ct);

        if (!hasRoleByPermission && !hasRoleByMembership)
        {
            var roleName = currentStepDef.RequiredRole?.Name ?? "Required Role";
            _log.LogWarning("User {UserId} attempted to approve Step {Step} but lacks role '{Role}'. Permissions: {@Perms}", 
                userId, stepInstance.StepOrder, roleName, permissions);
            
            throw new UnauthorizedAccessException($"You do not have permission to approve this step. Required role: '{roleName}'. (Current Permissions: [{string.Join(", ", permissions)}])");
        }

        // Prevent duplicate approval
        var existingRecords = await _workflow.GetApprovalRecordsForStepAsync(stepInstance.Id, ct);
        if (existingRecords.Any(r => r.ActorId == _currentUser.UserId))
            throw new DomainException("You have already submitted an approval for this step.");

        // Record approval
        var record = ApprovalRecord.Create(stepInstance.Id, _currentUser.UserId, ApprovalAction.Approve, request.Comment);
        await _workflow.AddApprovalRecordAsync(record, ct);
        await _uow.SaveChangesAsync(ct);

        // Evaluate step completion
        var outcome = await _evaluator.EvaluateAsync(stepInstance, workflowInstance, template, ct);

        bool stepAdvanced = false;
        string message;
        string docState;

        switch (outcome)
        {
            case WorkflowStepEvaluator.StepOutcome.WorkflowComplete:
                stepInstance.Complete();
                workflowInstance.Complete();
                DocumentStateMachine.Transition(version.State, WorkflowAction.Approve);
                version.SetState(DocumentState.Approved);
                document.SetState(DocumentState.Approved);
                await _workflow.UpdateStepInstanceAsync(stepInstance, ct);
                await _workflow.UpdateInstanceAsync(workflowInstance, ct);
                await _versions.UpdateAsync(version, ct);
                await _documents.UpdateAsync(document, ct);
                stepAdvanced = true;
                message  = "All approval steps complete. Document is now Approved.";
                docState = "approved";

                await _notifications.SendInAppAsync(
                    document.OwnerId, document.Id, "DOCUMENT_APPROVED",
                    "Document Approved",
                    $"Your document '{document.Title}' has been approved.", ct);
                break;

            case WorkflowStepEvaluator.StepOutcome.StepComplete:
                stepInstance.Complete();
                var nextStep = _evaluator.GetNextStep(template, stepInstance.StepOrder)!;
                workflowInstance.AdvanceToStep(nextStep.StepOrder);
                var nextStepInstance = instanceWithSteps?.StepInstances
                    .FirstOrDefault(s => s.StepOrder == nextStep.StepOrder);
                nextStepInstance?.Activate();
                await _workflow.UpdateStepInstanceAsync(stepInstance, ct);
                if (nextStepInstance is not null)
                    await _workflow.UpdateStepInstanceAsync(nextStepInstance, ct);
                await _workflow.UpdateInstanceAsync(workflowInstance, ct);
                stepAdvanced = true;
                message  = $"Step {stepInstance.StepOrder} complete. Advanced to step {nextStep.StepOrder}: {nextStep.Name}.";
                docState = "in_review";
                break;

            default:
                message  = "Approval recorded. Waiting for additional approvals.";
                docState = "in_review";
                break;
        }

        await _uow.SaveChangesAsync(ct);

        return new WorkflowActionResultDto(document.Id, version.Id, "approved", stepAdvanced, docState, message);
    }

    private async Task<IReadOnlyList<string>> GetPermissionsAsync(CancellationToken ct)
        => await _users.GetUserPermissionsAsync(_currentUser.UserId, ct);

    private static bool HasRequiredRole(IReadOnlyList<string> permissions)
    {
        // Check if user has global admin access or specific document approval permissions
        return permissions.Contains("admin:all")
            || permissions.Contains("doc:approve")
            || permissions.Contains("doc:review");
    }
}
