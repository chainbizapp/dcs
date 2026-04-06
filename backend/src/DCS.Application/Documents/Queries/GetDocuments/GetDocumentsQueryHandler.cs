using DCS.Application.Common.Models;
using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Queries.GetDocuments;

public class GetDocumentsQueryHandler : IRequestHandler<GetDocumentsQuery, PaginatedResult<DocumentSummaryDto>>
{
    private readonly IDocumentRepository _documents;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository     _users;

    public GetDocumentsQueryHandler(
        IDocumentRepository documents,
        ICurrentUserService currentUser,
        IUserRepository users)
    {
        _documents   = documents;
        _currentUser = currentUser;
        _users       = users;
    }

    public async Task<PaginatedResult<DocumentSummaryDto>> Handle(GetDocumentsQuery request, CancellationToken ct)
    {
        var userId   = _currentUser.UserId;
        var maxLevel = await _users.GetUserMaxConfidentialityLevelAsync(userId, ct);
        var caller   = await _users.GetByIdAsync(userId, ct);
        var permissions = await _users.GetUserPermissionsAsync(userId, ct);
        var hasCrossDept = permissions.Contains("admin:all") || permissions.Contains("cross_department");

        var pageSize = Math.Min(request.PageSize, 100);

        var (items, total) = await _documents.SearchAsync(
            request.Q,
            request.State,
            request.CategoryId,
            request.DepartmentId,
            request.OwnerId,
            request.ConfidentialityLevel,
            request.EffectiveDateFrom,
            request.EffectiveDateTo,
            request.ReviewDueDateFrom,
            request.ReviewDueDateTo,
            request.StorageProvider,
            request.Page,
            pageSize,
            request.SortBy,
            request.SortDesc,
            userId,
            maxLevel,
            caller?.DepartmentId,
            hasCrossDept,
            ct);

        var dtos = items.Select(DocumentMapper.ToSummaryDto).ToList();
        return new PaginatedResult<DocumentSummaryDto>(dtos, total, request.Page, pageSize);
    }
}
