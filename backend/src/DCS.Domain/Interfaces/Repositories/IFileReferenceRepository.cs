using DCS.Domain.Entities;
using DCS.Domain.Enums;

namespace DCS.Domain.Interfaces.Repositories;

public interface IFileReferenceRepository
{
    Task<FileReference?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<FileReference?> GetPrimaryForVersionAsync(Guid versionId, CancellationToken ct = default);
    Task<FileReference?> GetByRoleForVersionAsync(Guid versionId, FileRole role, CancellationToken ct = default);
    Task AddAsync(FileReference fileReference, CancellationToken ct = default);
}
