using DCS.Application.Common.Models;
using DCS.Application.Documents.DTOs;
using DCS.Domain.Enums;
using MediatR;

namespace DCS.Application.Documents.Queries.GetDocuments;

public record GetDocumentsQuery(
    string? Q,
    DocumentState? State,
    Guid? CategoryId,
    Guid? DepartmentId,
    Guid? OwnerId,
    string? ConfidentialityLevel,
    DateOnly? EffectiveDateFrom,
    DateOnly? EffectiveDateTo,
    DateOnly? ReviewDueDateFrom,
    DateOnly? ReviewDueDateTo,
    StorageProvider? StorageProvider,
    int Page,
    int PageSize,
    string SortBy,
    bool SortDesc) : IRequest<PaginatedResult<DocumentSummaryDto>>;
