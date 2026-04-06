using DCS.Application.Documents.DTOs;
using MediatR;

namespace DCS.Application.Documents.Queries.GetDocumentById;

public record GetDocumentByIdQuery(Guid DocumentId) : IRequest<DocumentDto?>;
