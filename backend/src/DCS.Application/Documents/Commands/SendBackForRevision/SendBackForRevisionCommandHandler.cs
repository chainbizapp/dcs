using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain;
using DCS.Domain.Enums;
using DCS.Domain.Exceptions;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Commands.SendBackForRevision;

public class SendBackForRevisionCommandHandler : IRequestHandler<SendBackForRevisionCommand, WorkflowSendBackResultDto>
{
    private readonly IDocumentRepository        _documents;
    private readonly IDocumentVersionRepository _versions;
    private readonly IWorkflowRepository        _workflow;
    private readonly INotificationService       _notifications;
    private readonly IUnitOfWork               _uow;

    public SendBackForRevisionCommandHandler(
        IDocumentRepository documents,
        IDocumentVersionRepository versions,
        IWorkflowRepository workflow,
        INotificationService notifications,
        IUnitOfWork uow)
    {
        _documents     = documents;
        _versions      = versions;
        _workflow      = workflow;
        _notifications = notifications;
        _uow           = uow;
    }

    public async Task<WorkflowSendBackResultDto> Handle(SendBackForRevisionCommand request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct)
                       ?? throw new NotFoundException("Document", request.DocumentId);

        var version = await _versions.GetByIdAsync(request.VersionId, ct)
                      ?? throw new NotFoundException("DocumentVersion", request.VersionId);

        if (version.State != DocumentState.InReview)
            throw new DomainException("Only In Review versions can be sent back for revision.");

        var workflowInstance = await _workflow.GetActiveInstanceForVersionAsync(version.Id, ct)
                               ?? throw new DomainException("No active workflow instance found.");

        // Recall the workflow instance
        workflowInstance.Recall();

        // Transition: InReview → Draft
        DocumentStateMachine.Transition(version.State, WorkflowAction.SendBackForRevision);
        version.SetState(DocumentState.Draft);
        document.SetState(DocumentState.Draft);

        await _workflow.UpdateInstanceAsync(workflowInstance, ct);
        await _versions.UpdateAsync(version, ct);
        await _documents.UpdateAsync(document, ct);
        await _uow.SaveChangesAsync(ct);

        await _notifications.SendInAppAsync(
            document.OwnerId, document.Id, "DOCUMENT_SENT_BACK",
            "Document Sent Back for Revision",
            $"'{document.Title}' has been sent back for revision.{(request.Comment is not null ? $" Comment: {request.Comment}" : "")}", ct);

        return new WorkflowSendBackResultDto(document.Id, version.Id, "sent_back", "draft");
    }
}
