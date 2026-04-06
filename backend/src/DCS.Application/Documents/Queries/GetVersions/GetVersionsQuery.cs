using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Queries.GetVersions;

public record GetVersionsQuery(Guid DocumentId) : IRequest<IReadOnlyList<DocumentVersionDto>>;
public record GetVersionByIdQuery(Guid DocumentId, Guid VersionId) : IRequest<DocumentVersionDto?>;
