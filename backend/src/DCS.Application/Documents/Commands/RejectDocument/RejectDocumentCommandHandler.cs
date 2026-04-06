using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain;
using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Exceptions;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Commands.RejectDocument;

public class RejectDocumentCommandHandler : IRequestHandler<RejectDocumentCommand, WorkflowRejectResultDto>
{
    private readonly IDocumentRepository        _documents;
    private readonly IDocumentVersionRepository _versions;
    private readonly IWorkflowRepository        _workflow;
    private readonly ICurrentUserService        _currentUser;
    private readonly INotificationService       _notifications;
    private readonly IUnitOfWork               _uow;

    public RejectDocumentCommandHandler(
        IDocumentRepository documents,
        IDocumentVersionRepository versions,
        IWorkflowRepository workflow,
        ICurrentUserService currentUser,
        INotificationService notifications,
        IUnitOfWork uow)
    {
        _documents     = documents;
        _versions      = versions;
        _workflow      = workflow;
        _currentUser   = currentUser;
        _notifications = notifications;
        _uow           = uow;
    }

    public async Task<WorkflowRejectResultDto> Handle(RejectDocumentCommand request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct)
                       ?? throw new NotFoundException("Document", request.DocumentId);

        var version = await _versions.GetByIdAsync(request.VersionId, ct)
                      ?? throw new NotFoundException("DocumentVersion", request.VersionId);

        if (version.State != DocumentState.InReview)
            throw new DomainException("Only In Review versions can be rejected.");

        var workflowInstance = await _workflow.GetActiveInstanceForVersionAsync(version.Id, ct)
                               ?? throw new DomainException("No active workflow instance found.");

        var stepInstance = await _workflow.GetActiveStepInstanceAsync(workflowInstance.Id, ct)
                          ?? throw new DomainException("No active workflow step found.");

        // Record the rejection
        var record = ApprovalRecord.Create(stepInstance.Id, _currentUser.UserId, ApprovalAction.Reject, request.Reason);
        await _workflow.AddApprovalRecordAsync(record, ct);

        // Terminate workflow
        stepInstance.Reject();
        workflowInstance.Reject();

        // Transition: InReview → Rejected → Draft (automatic)
        DocumentStateMachine.Transition(version.State, WorkflowAction.Reject);
        version.SetState(DocumentState.Rejected);
        DocumentStateMachine.Transition(DocumentState.Rejected, WorkflowAction.ReturnToDraft);
        version.SetState(DocumentState.Draft);
        document.SetState(DocumentState.Draft);

        await _workflow.UpdateStepInstanceAsync(stepInstance, ct);
        await _workflow.UpdateInstanceAsync(workflowInstance, ct);
        await _versions.UpdateAsync(version, ct);
        await _documents.UpdateAsync(document, ct);
        await _uow.SaveChangesAsync(ct);

        await _notifications.SendInAppAsync(
            document.OwnerId, document.Id, "DOCUMENT_REJECTED",
            "Document Rejected",
            $"Your document '{document.Title}' was rejected. Reason: {request.Reason}", ct);

        return new WorkflowRejectResultDto(document.Id, version.Id, "rejected", "draft", request.Reason);
    }
}
