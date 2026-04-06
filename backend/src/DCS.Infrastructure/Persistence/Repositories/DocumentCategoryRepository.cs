using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class DocumentCategoryRepository : IDocumentCategoryRepository
{
    private readonly DcsDbContext _db;

    public DocumentCategoryRepository(DcsDbContext db) => _db = db;

    public async Task<List<DocumentCategory>> ListAllAsync(CancellationToken ct = default)
    {
        return await _db.DocumentCategories
                        .AsNoTracking()
                        .OrderBy(c => c.Name)
                        .ToListAsync(ct);
    }

    public async Task<DocumentCategory?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.DocumentCategories
                        .Include(c => c.WorkflowTemplate)
                            .ThenInclude(wt => wt!.Steps)
                                .ThenInclude(s => s.RequiredRole)
                        .AsNoTracking()
                        .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task AddAsync(DocumentCategory category, CancellationToken ct = default)
        => await _db.DocumentCategories.AddAsync(category, ct);

    public Task UpdateAsync(DocumentCategory category, CancellationToken ct = default)
    {
        _db.DocumentCategories.Update(category);
        return Task.CompletedTask;
    }

    public Task<bool> HasActiveDocumentsAsync(Guid categoryId, CancellationToken ct = default)
        => _db.Documents.AnyAsync(d => d.CategoryId == categoryId, ct);
}
