using DCS.Domain.Entities;

namespace DCS.Domain.Interfaces.Repositories;

public interface IDocumentVersionRepository
{
    Task<DocumentVersion?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<DocumentVersion?> GetLatestAsync(Guid documentId, CancellationToken ct = default);
    Task<IReadOnlyList<DocumentVersion>> GetAllForDocumentAsync(Guid documentId, CancellationToken ct = default);
    Task<DocumentVersion?> GetActiveInReviewAsync(Guid documentId, CancellationToken ct = default);
    Task<(int Major, int Minor)> GetNextVersionNumberAsync(Guid documentId, bool isMajor, CancellationToken ct = default);
    Task AddAsync(DocumentVersion version, CancellationToken ct = default);
    Task UpdateAsync(DocumentVersion version, CancellationToken ct = default);
}
