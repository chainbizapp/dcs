using DCS.Domain.Entities;
using DCS.Domain.Enums;

namespace DCS.Domain.Interfaces.Repositories;

public interface IDocumentRepository
{
    Task<Document?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Document?> GetByCodeAsync(string documentCode, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string documentCode, CancellationToken ct = default);
    Task<(IReadOnlyList<Document> Items, int TotalCount)> SearchAsync(
        string? query,
        DocumentState? state,
        Guid? categoryId,
        Guid? departmentId,
        Guid? ownerId,
        string? confidentialityLevel,
        DateOnly? effectiveDateFrom,
        DateOnly? effectiveDateTo,
        DateOnly? reviewDueDateFrom,
        DateOnly? reviewDueDateTo,
        StorageProvider? storageProvider,
        int page,
        int pageSize,
        string sortBy,
        bool sortDesc,
        Guid? callerUserId,
        string? callerMaxConfidentialityLevel,
        Guid? callerDepartmentId,
        bool callerHasCrossDepartmentAccess,
        CancellationToken ct = default);
    Task AddAsync(Document document, CancellationToken ct = default);
    Task UpdateAsync(Document document, CancellationToken ct = default);
    Task<bool> HasVersionInReviewAsync(Guid documentId, CancellationToken ct = default);
}
