using DCS.Domain.Entities;

namespace DCS.Domain.Interfaces.Repositories;

public interface IFileReferenceRepository
{
    Task<FileReference?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<FileReference?> GetPrimaryForVersionAsync(Guid versionId, CancellationToken ct = default);
    Task AddAsync(FileReference fileReference, CancellationToken ct = default);
}
