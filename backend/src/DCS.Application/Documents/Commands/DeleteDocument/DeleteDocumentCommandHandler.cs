using DCS.Application.Common.Exceptions;
using DCS.Application.Interfaces;
using DCS.Domain.Enums;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Commands.DeleteDocument;

public class DeleteDocumentCommandHandler : IRequestHandler<DeleteDocumentCommand>
{
    private readonly IDocumentRepository _documents;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork        _uow;

    public DeleteDocumentCommandHandler(
        IDocumentRepository documents,
        ICurrentUserService currentUser,
        IUnitOfWork uow)
    {
        _documents   = documents;
        _currentUser = currentUser;
        _uow         = uow;
    }

    public async Task Handle(DeleteDocumentCommand request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct)
                       ?? throw new NotFoundException("Document", request.DocumentId);

        if (document.State == DocumentState.Effective)
            throw new ConflictException("Document is in Effective state. Mark it Obsolete before deleting.");

        document.SoftDelete(_currentUser.UserId);
        await _documents.UpdateAsync(document, ct);
        await _uow.SaveChangesAsync(ct);
    }
}
