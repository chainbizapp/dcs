using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class DocumentRepository : IDocumentRepository
{
    private readonly DcsDbContext _db;

    public DocumentRepository(DcsDbContext db) => _db = db;

    public Task<Document?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Documents
              .Include(d => d.Category)
              .Include(d => d.Department)
              .Include(d => d.Owner)
              .Include(d => d.ActiveVersion)
                  .ThenInclude(v => v.FileReferences)
              .FirstOrDefaultAsync(d => d.Id == id, ct);

    public Task<Document?> GetByCodeAsync(string documentCode, CancellationToken ct = default)
        => _db.Documents.FirstOrDefaultAsync(d => d.DocumentCode == documentCode, ct);

    public Task<bool> CodeExistsAsync(string documentCode, CancellationToken ct = default)
        => _db.Documents.AnyAsync(d => d.DocumentCode == documentCode, ct);

    public async Task<(IReadOnlyList<Document> Items, int TotalCount)> SearchAsync(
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
        CancellationToken ct = default)
    {
        var q = _db.Documents
                   .Include(d => d.Category)
                   .Include(d => d.Department)
                   .Include(d => d.Owner)
                   .Include(d => d.ActiveVersion)
                       .ThenInclude(v => v.FileReferences)
                   .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
            q = q.Where(d => EF.Functions.ILike(d.Title, $"%{query}%")
                           || EF.Functions.ILike(d.DocumentCode, $"%{query}%"));

        if (state.HasValue)
            q = q.Where(d => d.State == state.Value);

        if (categoryId.HasValue)
            q = q.Where(d => d.CategoryId == categoryId.Value);

        if (departmentId.HasValue)
            q = q.Where(d => d.DepartmentId == departmentId.Value);

        if (ownerId.HasValue)
            q = q.Where(d => d.OwnerId == ownerId.Value);

        if (!string.IsNullOrWhiteSpace(confidentialityLevel))
            q = q.Where(d => d.ConfidentialityLevel == confidentialityLevel);

        if (effectiveDateFrom.HasValue)
            q = q.Where(d => d.EffectiveDate >= effectiveDateFrom.Value);

        if (effectiveDateTo.HasValue)
            q = q.Where(d => d.EffectiveDate <= effectiveDateTo.Value);

        if (reviewDueDateFrom.HasValue)
            q = q.Where(d => d.ReviewDueDate >= reviewDueDateFrom.Value);

        if (reviewDueDateTo.HasValue)
            q = q.Where(d => d.ReviewDueDate <= reviewDueDateTo.Value);

        if (storageProvider.HasValue)
            q = q.Where(d => d.Versions.Any(v =>
                    v.FileReferences.Any(f => f.StorageProvider == storageProvider.Value)));

        // Confidentiality filter — callerMaxConfidentialityLevel restricts visible levels
        if (!string.IsNullOrWhiteSpace(callerMaxConfidentialityLevel))
        {
            var allowed = GetAllowedLevels(callerMaxConfidentialityLevel);
            q = q.Where(d => allowed.Contains(d.ConfidentialityLevel));
        }

        // Department isolation when caller lacks cross-department access
        if (!callerHasCrossDepartmentAccess && callerUserId.HasValue)
        {
            q = q.Where(d => d.OwnerId == callerUserId.Value
                           || d.DepartmentId == callerDepartmentId
                           || d.DepartmentId == null);
        }

        var total = await q.CountAsync(ct);

        q = sortBy.ToLowerInvariant() switch
        {
            "title"          => sortDesc ? q.OrderByDescending(d => d.Title)          : q.OrderBy(d => d.Title),
            "documentcode"   => sortDesc ? q.OrderByDescending(d => d.DocumentCode)   : q.OrderBy(d => d.DocumentCode),
            "state"          => sortDesc ? q.OrderByDescending(d => d.State)          : q.OrderBy(d => d.State),
            "reviewduedate"  => sortDesc ? q.OrderByDescending(d => d.ReviewDueDate)  : q.OrderBy(d => d.ReviewDueDate),
            "effectivedate"  => sortDesc ? q.OrderByDescending(d => d.EffectiveDate)  : q.OrderBy(d => d.EffectiveDate),
            _                => sortDesc ? q.OrderByDescending(d => d.UpdatedAt)      : q.OrderBy(d => d.UpdatedAt),
        };

        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task AddAsync(Document document, CancellationToken ct = default)
    {
        await _db.Documents.AddAsync(document, ct);
    }

    public Task UpdateAsync(Document document, CancellationToken ct = default)
    {
        _db.Documents.Update(document);
        return Task.CompletedTask;
    }

    public Task<bool> HasVersionInReviewAsync(Guid documentId, CancellationToken ct = default)
        => _db.DocumentVersions.AnyAsync(
               v => v.DocumentId == documentId && v.State == DocumentState.InReview, ct);

    private static IReadOnlyList<string> GetAllowedLevels(string maxLevel) => maxLevel.ToLowerInvariant() switch
    {
        "restricted"    => ["public", "internal", "confidential", "restricted"],
        "confidential"  => ["public", "internal", "confidential"],
        "internal"      => ["public", "internal"],
        _               => ["public"],
    };
}
