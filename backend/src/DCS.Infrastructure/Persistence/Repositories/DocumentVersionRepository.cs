using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class DocumentVersionRepository : IDocumentVersionRepository
{
    private readonly DcsDbContext _db;

    public DocumentVersionRepository(DcsDbContext db) => _db = db;

    public Task<DocumentVersion?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.DocumentVersions
              .Include(v => v.FileReferences)
              .Include(v => v.WorkflowInstance)
              .FirstOrDefaultAsync(v => v.Id == id, ct);

    public Task<DocumentVersion?> GetLatestAsync(Guid documentId, CancellationToken ct = default)
        => _db.DocumentVersions
              .Where(v => v.DocumentId == documentId)
              .OrderByDescending(v => v.VersionMajor)
              .ThenByDescending(v => v.VersionMinor)
              .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<DocumentVersion>> GetAllForDocumentAsync(Guid documentId, CancellationToken ct = default)
    {
        return await _db.DocumentVersions
                        .Where(v => v.DocumentId == documentId)
                        .Include(v => v.FileReferences)
                        .OrderByDescending(v => v.VersionMajor)
                        .ThenByDescending(v => v.VersionMinor)
                        .ToListAsync(ct);
    }

    public Task<DocumentVersion?> GetActiveInReviewAsync(Guid documentId, CancellationToken ct = default)
        => _db.DocumentVersions
              .Include(v => v.WorkflowInstance)
              .FirstOrDefaultAsync(
                  v => v.DocumentId == documentId && v.State == DocumentState.InReview, ct);

    public async Task<(int Major, int Minor)> GetNextVersionNumberAsync(Guid documentId, bool isMajor, CancellationToken ct = default)
    {
        var latest = await _db.DocumentVersions
                               .Where(v => v.DocumentId == documentId)
                               .OrderByDescending(v => v.VersionMajor)
                               .ThenByDescending(v => v.VersionMinor)
                               .FirstOrDefaultAsync(ct);

        if (latest is null)
            return (1, 0);

        return isMajor
            ? (latest.VersionMajor + 1, 0)
            : (latest.VersionMajor, latest.VersionMinor + 1);
    }

    public async Task AddAsync(DocumentVersion version, CancellationToken ct = default)
    {
        await _db.DocumentVersions.AddAsync(version, ct);
    }

    public Task UpdateAsync(DocumentVersion version, CancellationToken ct = default)
    {
        _db.DocumentVersions.Update(version);
        return Task.CompletedTask;
    }
}
