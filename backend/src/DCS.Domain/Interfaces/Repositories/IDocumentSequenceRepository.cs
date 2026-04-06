namespace DCS.Domain.Interfaces.Repositories;

public interface IDocumentSequenceRepository
{
    /// <summary>
    /// Gets and increments the next running number for a Category-Department combination.
    /// Implementation should handle concurrency (e.g. using row-level locking or retries).
    /// </summary>
    Task<int> GetNextNumberAsync(Guid categoryId, Guid departmentId, CancellationToken ct = default);
}
