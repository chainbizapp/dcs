using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain;
using DCS.Domain.Enums;
using DCS.Domain.Exceptions;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Commands.MarkObsolete;

public class MarkObsoleteCommandHandler : IRequestHandler<MarkObsoleteCommand, MarkObsoleteResultDto>
{
    private readonly IDocumentRepository        _documents;
    private readonly IDocumentVersionRepository _versions;
    private readonly INotificationService       _notifications;
    private readonly IUnitOfWork               _uow;

    public MarkObsoleteCommandHandler(
        IDocumentRepository documents,
        IDocumentVersionRepository versions,
        INotificationService notifications,
        IUnitOfWork uow)
    {
        _documents     = documents;
        _versions      = versions;
        _notifications = notifications;
        _uow           = uow;
    }

    public async Task<MarkObsoleteResultDto> Handle(MarkObsoleteCommand request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct)
                       ?? throw new NotFoundException("Document", request.DocumentId);

        if (document.State != DocumentState.Effective)
            throw new DomainException("Only Effective documents can be marked Obsolete.");

        // Transition the active version
        if (document.ActiveVersionId.HasValue)
        {
            var activeVersion = await _versions.GetByIdAsync(document.ActiveVersionId.Value, ct);
            if (activeVersion is not null)
            {
                DocumentStateMachine.Transition(activeVersion.State, WorkflowAction.MarkObsolete);
                activeVersion.SetState(DocumentState.Obsolete);
                await _versions.UpdateAsync(activeVersion, ct);
            }
        }

        DocumentStateMachine.Transition(document.State, WorkflowAction.MarkObsolete);
        document.SetState(DocumentState.Obsolete);
        await _documents.UpdateAsync(document, ct);
        await _uow.SaveChangesAsync(ct);

        return new MarkObsoleteResultDto(document.Id, "obsolete");
    }
}
