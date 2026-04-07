using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence.Repositories;

public class WorkflowRepository : IWorkflowRepository
{
    private readonly DcsDbContext _db;

    public WorkflowRepository(DcsDbContext db) => _db = db;

    public Task<WorkflowTemplate?> GetTemplateByIdAsync(Guid id, CancellationToken ct = default)
        => _db.WorkflowTemplates.FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<WorkflowTemplate?> GetTemplateWithStepsAsync(Guid id, CancellationToken ct = default)
        => _db.WorkflowTemplates
              .Include(t => t.Steps.OrderBy(s => s.StepOrder))
              .ThenInclude(s => s.RequiredRole)
              .FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<WorkflowInstance?> GetActiveInstanceForVersionAsync(Guid versionId, CancellationToken ct = default)
        => _db.WorkflowInstances
              .FirstOrDefaultAsync(
                  w => w.VersionId == versionId && w.State == WorkflowInstanceState.Active, ct);

    public Task<WorkflowInstance?> GetLatestInstanceForVersionAsync(Guid versionId, CancellationToken ct = default)
        => _db.WorkflowInstances
              .Where(w => w.VersionId == versionId)
              .OrderByDescending(w => w.StartedAt)
              .FirstOrDefaultAsync(ct);

    public Task<WorkflowInstance?> GetInstanceWithStepsAsync(Guid instanceId, CancellationToken ct = default)
        => _db.WorkflowInstances
              .Include(w => w.StepInstances.OrderBy(s => s.StepOrder))
                  .ThenInclude(s => s.Step)
                      .ThenInclude(step => step.RequiredRole)
              .Include(w => w.StepInstances)
                  .ThenInclude(s => s.ApprovalRecords)
                      .ThenInclude(r => r.Actor)
              .FirstOrDefaultAsync(w => w.Id == instanceId, ct);

    public Task<WorkflowStepInstance?> GetActiveStepInstanceAsync(Guid workflowInstanceId, CancellationToken ct = default)
        => _db.WorkflowStepInstances
              .Include(s => s.ApprovalRecords)
              .FirstOrDefaultAsync(
                  s => s.WorkflowInstanceId == workflowInstanceId
                    && s.State == WorkflowStepInstanceState.Active, ct);

    public async Task AddInstanceAsync(WorkflowInstance instance, CancellationToken ct = default)
    {
        await _db.WorkflowInstances.AddAsync(instance, ct);
    }

    public Task UpdateInstanceAsync(WorkflowInstance instance, CancellationToken ct = default)
    {
        _db.WorkflowInstances.Update(instance);
        return Task.CompletedTask;
    }

    public async Task AddStepInstanceAsync(WorkflowStepInstance stepInstance, CancellationToken ct = default)
    {
        await _db.WorkflowStepInstances.AddAsync(stepInstance, ct);
    }

    public Task UpdateStepInstanceAsync(WorkflowStepInstance stepInstance, CancellationToken ct = default)
    {
        _db.WorkflowStepInstances.Update(stepInstance);
        return Task.CompletedTask;
    }

    public async Task AddApprovalRecordAsync(ApprovalRecord record, CancellationToken ct = default)
    {
        await _db.ApprovalRecords.AddAsync(record, ct);
    }

    public async Task<IReadOnlyList<ApprovalRecord>> GetApprovalRecordsForStepAsync(Guid stepInstanceId, CancellationToken ct = default)
    {
        return await _db.ApprovalRecords
                        .Include(a => a.Actor)
                        .Where(a => a.StepInstanceId == stepInstanceId)
                        .OrderBy(a => a.CreatedAt)
                        .ToListAsync(ct);
    }

    public Task<List<WorkflowTemplate>> ListTemplatesAsync(CancellationToken ct = default)
        => _db.WorkflowTemplates
              .Include(t => t.Steps.OrderBy(s => s.StepOrder))
              .ThenInclude(s => s.RequiredRole)
              .OrderBy(t => t.Name)
              .ToListAsync(ct);

    public async Task AddTemplateAsync(WorkflowTemplate template, CancellationToken ct = default)
        => await _db.WorkflowTemplates.AddAsync(template, ct);

    public async Task AddWorkflowStepAsync(WorkflowStep step, CancellationToken ct = default)
        => await _db.WorkflowSteps.AddAsync(step, ct);

    public Task UpdateTemplateAsync(WorkflowTemplate template, CancellationToken ct = default)
    {
        _db.WorkflowTemplates.Update(template);
        return Task.CompletedTask;
    }

    public async Task RemoveAllStepsAsync(Guid templateId, CancellationToken ct = default)
    {
        var steps = await _db.WorkflowSteps.Where(s => s.TemplateId == templateId).ToListAsync(ct);
        _db.WorkflowSteps.RemoveRange(steps);
    }

    public Task<bool> HasActiveUsageAsync(Guid templateId, CancellationToken ct = default)
        => _db.DocumentCategories.AnyAsync(c => c.WorkflowTemplateId == templateId, ct);
}
