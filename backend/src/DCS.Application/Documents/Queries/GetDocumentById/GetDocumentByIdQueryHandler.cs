using DCS.Application.Documents.DTOs;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Queries.GetDocumentById;

public class GetDocumentByIdQueryHandler : IRequestHandler<GetDocumentByIdQuery, DocumentDto?>
{
    private readonly IDocumentRepository _documents;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository     _users;

    public GetDocumentByIdQueryHandler(
        IDocumentRepository documents,
        ICurrentUserService currentUser,
        IUserRepository users)
    {
        _documents   = documents;
        _currentUser = currentUser;
        _users       = users;
    }

    public async Task<DocumentDto?> Handle(GetDocumentByIdQuery request, CancellationToken ct)
    {
        var document = await _documents.GetByIdAsync(request.DocumentId, ct);
        if (document is null)
            return null;

        var userId = _currentUser.UserId;

        // Document owners always have full access to their own documents,
        // matching the list query's "d.OwnerId == callerUserId" owner exception.
        if (document.OwnerId == userId)
            return DocumentMapper.ToDto(document);

        // Confidentiality access check — return null (→ 404) to prevent enumeration
        var maxLevel = await _users.GetUserMaxConfidentialityLevelAsync(userId, ct);
        if (!IsAccessible(document.ConfidentialityLevel, maxLevel))
            return null;

        // Department scoping — callers without cross-department access can only see their department
        var permissions = _currentUser.Permissions;
        if (!permissions.Contains("admin:all") && !permissions.Contains("cross_department"))
        {
            var caller = await _users.GetByIdAsync(userId, ct);
            if (caller?.DepartmentId is not null
                && document.DepartmentId is not null
                && document.DepartmentId != caller.DepartmentId)
            {
                return null; // not visible — return 404 to prevent enumeration
            }
        }

        return DocumentMapper.ToDto(document);
    }

    private static bool IsAccessible(string docLevel, string? callerMaxLevel)
    {
        var order = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["public"]       = 0,
            ["internal"]     = 1,
            ["confidential"] = 2,
            ["restricted"]   = 3,
        };

        var docOrd    = order.GetValueOrDefault(docLevel,    0);
        var callerOrd = order.GetValueOrDefault(callerMaxLevel ?? "public", 0);
        return callerOrd >= docOrd;
    }
}
