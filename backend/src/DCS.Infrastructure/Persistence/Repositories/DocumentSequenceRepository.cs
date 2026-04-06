using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class DocumentSequenceRepository : IDocumentSequenceRepository
{
    private readonly DcsDbContext _db;

    public DocumentSequenceRepository(DcsDbContext db) => _db = db;

    public async Task<int> GetNextNumberAsync(Guid categoryId, Guid departmentId, CancellationToken ct = default)
    {
        // Use a transaction or row-level locking if possible. 
        // For Postgres, we can use "FOR UPDATE" but for simplicity here we'll use a standard find-and-update.
        // In a high-concurrency scenario, a more robust implementation would use raw SQL or a retry loop.
        
        var sequence = await _db.DocumentSequences
            .FirstOrDefaultAsync(s => s.CategoryId == categoryId && s.DepartmentId == departmentId, ct);

        if (sequence == null)
        {
            sequence = DocumentSequence.Create(categoryId, departmentId);
            await _db.DocumentSequences.AddAsync(sequence, ct);
        }

        var next = sequence.Increment();
        
        // We don't SaveChanges here, let the UnitOfWork handle it
        return next;
    }
}
