using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Documents.EventHandlers;
using DCS.Application.Interfaces;
using DCS.Domain;
using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Exceptions;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Commands.SubmitForReview;

public class SubmitForReviewCommandHandler : IRequestHandler<SubmitForReviewCommand, WorkflowSubmitResultDto>
{
    private readonly IDocumentRepository        _documents;
    private readonly IDocumentVersionRepository _versions;
    private readonly IWorkflowRepository        _workflow;
    private readonly ICurrentUserService        _currentUser;
    private readonly INotificationService       _notifications;
    private readonly IPublisher                _publisher;
    private readonly IUnitOfWork               _uow;

    public SubmitForReviewCommandHandler(
        IDocumentRepository documents,
        IDocumentVersionRepository versions,
        IWorkflowRepository workflow,
        ICurrentUserService currentUser,
        INotificationService notifications,
        IPublisher publisher,
        IUnitOfWork uow)
    {
        _documents     = documents;
        _versions      = versions;
        _workflow      = workflow;
        _currentUser   = currentUser;
        _notifications = notifications;
        _publisher     = publisher;
        _uow           = uow;
    }

    public async Task<WorkflowSubmitResultDto> Handle(SubmitForReviewCommand request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct)
                       ?? throw new NotFoundException("Document", request.DocumentId);

        var version = await _versions.GetByIdAsync(request.VersionId, ct)
                      ?? throw new NotFoundException("DocumentVersion", request.VersionId);

        if (version.DocumentId != request.DocumentId)
            throw new NotFoundException("DocumentVersion", request.VersionId);

        if (version.State != DocumentState.Draft)
            throw new DomainException($"Only Draft versions can be submitted for review. Current state: {version.State}.");

        // FR-009a: concurrent in-review guard
        if (await _documents.HasVersionInReviewAsync(request.DocumentId, ct))
            throw new VersionInReviewException(request.DocumentId);

        // Resolve workflow template: category template or system default
        var template = document.Category?.WorkflowTemplateId is not null
            ? await _workflow.GetTemplateWithStepsAsync(document.Category.WorkflowTemplateId.Value, ct)
            : null;

        if (template is null || !template.Steps.Any())
            throw new InvalidOperationException("No workflow template is configured for this document's category.");

        var firstStep = template.Steps.OrderBy(s => s.StepOrder).First();

        // Transition version → InReview
        DocumentStateMachine.Transition(version.State, WorkflowAction.SubmitForReview);
        version.SetState(DocumentState.InReview);
        document.SetState(DocumentState.InReview);

        // Create WorkflowInstance + first WorkflowStepInstance
        var instance = WorkflowInstance.Create(version.Id, template.Id, firstStep.StepOrder);
        await _workflow.AddInstanceAsync(instance, ct);
        await _uow.SaveChangesAsync(ct);

        version.SetWorkflowInstance(instance.Id);

        var stepInstance = WorkflowStepInstance.Create(instance.Id, firstStep.Id, firstStep.StepOrder, isActive: true);
        await _workflow.AddStepInstanceAsync(stepInstance, ct);

        // Create pending step instances for remaining steps
        foreach (var step in template.Steps.OrderBy(s => s.StepOrder).Skip(1))
        {
            var pending = WorkflowStepInstance.Create(instance.Id, step.Id, step.StepOrder, isActive: false);
            await _workflow.AddStepInstanceAsync(pending, ct);
        }

        await _versions.UpdateAsync(version, ct);
        await _documents.UpdateAsync(document, ct);
        await _uow.SaveChangesAsync(ct);

        // Notify users holding the first step's required role
        await _publisher.Publish(new DocumentSubmittedNotification(
            document.Id,
            document.DocumentCode,
            document.Title,
            version.Id,
            version.VersionLabel,
            firstStep.RequiredRoleId), ct);

        return new WorkflowSubmitResultDto(
            document.Id,
            version.Id,
            version.VersionLabel,
            "in_review",
            instance.Id,
            new WorkflowCurrentStepDto(
                firstStep.StepOrder,
                firstStep.Name,
                firstStep.RequiredRole?.Name ?? string.Empty,
                firstStep.QuorumType.ToString().ToLowerInvariant()));
    }
}
