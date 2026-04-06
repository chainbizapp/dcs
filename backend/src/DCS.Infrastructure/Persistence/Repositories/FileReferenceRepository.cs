using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class FileReferenceRepository : IFileReferenceRepository
{
    private readonly DcsDbContext _db;

    public FileReferenceRepository(DcsDbContext db) => _db = db;

    public Task<FileReference?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.FileReferences.FirstOrDefaultAsync(f => f.Id == id, ct);

    public Task<FileReference?> GetPrimaryForVersionAsync(Guid versionId, CancellationToken ct = default)
        => _db.FileReferences
              .Where(f => f.VersionId == versionId)
              .OrderByDescending(f => f.UploadedAt)
              .FirstOrDefaultAsync(ct);

    public async Task AddAsync(FileReference fileReference, CancellationToken ct = default)
    {
        await _db.FileReferences.AddAsync(fileReference, ct);
    }
}
