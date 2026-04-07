using DCS.Domain.Entities;
using DCS.Domain.Enums;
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
              .OrderBy(f => f.Role) // ReviewCopy (1) after Source (0); prefer ReviewCopy via caller
              .OrderByDescending(f => f.UploadedAt)
              .FirstOrDefaultAsync(ct);

    public Task<FileReference?> GetByRoleForVersionAsync(Guid versionId, FileRole role, CancellationToken ct = default)
        => _db.FileReferences
              .FirstOrDefaultAsync(f => f.VersionId == versionId && f.Role == role, ct);

    public async Task AddAsync(FileReference fileReference, CancellationToken ct = default)
    {
        await _db.FileReferences.AddAsync(fileReference, ct);
    }
}
