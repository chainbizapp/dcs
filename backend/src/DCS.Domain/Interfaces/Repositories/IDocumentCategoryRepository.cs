using DCS.Domain.Entities;

namespace DCS.Domain.Interfaces.Repositories;

public interface IDocumentCategoryRepository
{
    Task<List<DocumentCategory>> ListAllAsync(CancellationToken ct = default);
    Task<DocumentCategory?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(DocumentCategory category, CancellationToken ct = default);
    Task UpdateAsync(DocumentCategory category, CancellationToken ct = default);
    Task<bool> HasActiveDocumentsAsync(Guid categoryId, CancellationToken ct = default);
}
