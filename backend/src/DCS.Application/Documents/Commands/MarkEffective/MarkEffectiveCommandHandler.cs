using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain;
using DCS.Domain.Enums;
using DCS.Domain.Exceptions;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Commands.MarkEffective;

public class MarkEffectiveCommandHandler : IRequestHandler<MarkEffectiveCommand, MarkEffectiveResultDto>
{
    private readonly IDocumentRepository        _documents;
    private readonly IDocumentVersionRepository _versions;
    private readonly INotificationService       _notifications;
    private readonly IUserRepository            _users;
    private readonly IUnitOfWork               _uow;

    public MarkEffectiveCommandHandler(
        IDocumentRepository documents,
        IDocumentVersionRepository versions,
        INotificationService notifications,
        IUserRepository users,
        IUnitOfWork uow)
    {
        _documents     = documents;
        _versions      = versions;
        _notifications = notifications;
        _users         = users;
        _uow           = uow;
    }

    public async Task<MarkEffectiveResultDto> Handle(MarkEffectiveCommand request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct)
                       ?? throw new NotFoundException("Document", request.DocumentId);

        var version = await _versions.GetByIdAsync(request.VersionId, ct)
                      ?? throw new NotFoundException("DocumentVersion", request.VersionId);

        if (version.State != DocumentState.Approved)
            throw new DomainException("Only Approved versions can be marked Effective.");

        // Obsolete the currently effective version (if any)
        Guid? previousObsoleted = null;
        if (document.ActiveVersionId.HasValue && document.ActiveVersionId != version.Id)
        {
            var currentEffective = await _versions.GetByIdAsync(document.ActiveVersionId.Value, ct);
            if (currentEffective?.State == DocumentState.Effective)
            {
                DocumentStateMachine.Transition(currentEffective.State, WorkflowAction.MarkObsolete);
                currentEffective.SetState(DocumentState.Obsolete);
                await _versions.UpdateAsync(currentEffective, ct);
                previousObsoleted = currentEffective.Id;
            }
        }

        // Transition to Effective
        DocumentStateMachine.Transition(version.State, WorkflowAction.MarkEffective);
        version.SetState(DocumentState.Effective);
        document.SetState(DocumentState.Effective);
        document.SetActiveVersion(version.Id);

        await _versions.UpdateAsync(version, ct);
        await _documents.UpdateAsync(document, ct);
        await _uow.SaveChangesAsync(ct);

        // Always notify the document owner
        await _notifications.SendInAppAsync(
            document.OwnerId, document.Id, "DOCUMENT_EFFECTIVE",
            "Document Now Effective",
            $"Document '{document.Title}' version {version.VersionLabel} is now Effective.", ct);

        // Broadcast to all active users in the document's department (skip owner — already notified above)
        if (document.DepartmentId.HasValue)
        {
            var deptUsers = await _users.GetActiveUsersByDepartmentAsync(document.DepartmentId.Value, ct);
            foreach (var u in deptUsers.Where(u => u.Id != document.OwnerId))
            {
                await _notifications.SendInAppAsync(
                    u.Id, document.Id, "DOCUMENT_PUBLISHED",
                    $"New Document Published: {document.DocumentCode}",
                    $"'{document.Title}' (v{version.VersionLabel}) has been published and is now Effective in your department.", ct);
            }
        }

        return new MarkEffectiveResultDto(document.Id, version.Id, "effective", previousObsoleted);
    }
}
