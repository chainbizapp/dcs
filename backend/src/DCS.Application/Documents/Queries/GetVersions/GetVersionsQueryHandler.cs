using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Queries.GetVersions;

public class GetVersionsQueryHandler :
    IRequestHandler<GetVersionsQuery, IReadOnlyList<DocumentVersionDto>>,
    IRequestHandler<GetVersionByIdQuery, DocumentVersionDto?>
{
    private readonly IDocumentRepository        _documents;
    private readonly IDocumentVersionRepository _versions;
    private readonly IUserRepository            _users;
    private readonly ICurrentUserService        _currentUser;

    public GetVersionsQueryHandler(
        IDocumentRepository documents,
        IDocumentVersionRepository versions,
        IUserRepository users,
        ICurrentUserService currentUser)
    {
        _documents   = documents;
        _versions    = versions;
        _users       = users;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<DocumentVersionDto>> Handle(GetVersionsQuery request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct)
                ?? throw new NotFoundException("Document", request.DocumentId);

        var versions = await _versions.GetAllForDocumentAsync(request.DocumentId, ct);

        var creatorIds = versions.Select(v => v.CreatedBy).Distinct().ToList();
        var creators   = new Dictionary<Guid, string>();
        foreach (var id in creatorIds)
        {
            var u = await _users.GetByIdAsync(id, ct);
            if (u is not null) creators[id] = u.DisplayName;
        }

        return versions.Select(v =>
            DocumentMapper.ToVersionDto(v, creators.GetValueOrDefault(v.CreatedBy, "Unknown"), document.DocumentCode, document.Title)).ToList();
    }

    public async Task<DocumentVersionDto?> Handle(GetVersionByIdQuery request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct);
        if (document is null) return null;

        var version = await _versions.GetByIdAsync(request.VersionId, ct);
        if (version is null || version.DocumentId != request.DocumentId)
            return null;

        var creator = await _users.GetByIdAsync(version.CreatedBy, ct);
        return DocumentMapper.ToVersionDto(version, creator?.DisplayName ?? string.Empty, document.DocumentCode, document.Title);
    }
}
