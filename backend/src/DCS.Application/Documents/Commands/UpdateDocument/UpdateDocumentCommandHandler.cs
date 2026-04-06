using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain.Enums;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Commands.UpdateDocument;

public class UpdateDocumentCommandHandler : IRequestHandler<UpdateDocumentCommand, DocumentDto>
{
    private readonly IDocumentRepository _documents;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository     _users;
    private readonly IUnitOfWork        _uow;

    public UpdateDocumentCommandHandler(
        IDocumentRepository documents,
        ICurrentUserService currentUser,
        IUserRepository users,
        IUnitOfWork uow)
    {
        _documents   = documents;
        _currentUser = currentUser;
        _users       = users;
        _uow         = uow;
    }

    public async Task<DocumentDto> Handle(UpdateDocumentCommand request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct)
                       ?? throw new NotFoundException("Document", request.DocumentId);

        var permissions = await _users.GetUserPermissionsAsync(_currentUser.UserId, ct);
        var isOwner     = document.OwnerId == _currentUser.UserId;
        var isPrivileged = permissions.Contains("admin:all") || permissions.Contains("doc:edit");

        // Document owners may only edit Draft documents
        if (isOwner && !isPrivileged && document.State != DocumentState.Draft)
            throw new UnauthorizedAccessException("Document owners may only edit documents in Draft state.");

        if (!isOwner && !isPrivileged)
            throw new UnauthorizedAccessException("You do not have permission to edit this document.");

        document.UpdateMetadata(
            request.Title ?? document.Title,
            request.DepartmentId ?? document.DepartmentId,
            request.ConfidentialityLevel ?? document.ConfidentialityLevel,
            request.Tags ?? document.Tags,
            request.EffectiveDate ?? document.EffectiveDate,
            request.ReviewDueDate ?? document.ReviewDueDate);

        await _documents.UpdateAsync(document, ct);
        await _uow.SaveChangesAsync(ct);

        var saved = await _documents.GetByIdAsync(document.Id, ct) ?? document;
        return DocumentMapper.ToDto(saved);
    }
}
