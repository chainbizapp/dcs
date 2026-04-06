using DCS.Application.Common.Exceptions;
using DCS.Application.Documents.DTOs;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Documents.Queries.GetWorkflow;

public class GetWorkflowQueryHandler : IRequestHandler<GetWorkflowQuery, WorkflowInstanceDto?>
{
    private readonly IWorkflowRepository _workflow;
    private readonly IDocumentVersionRepository _versions;
    private readonly IDocumentRepository _documents;
    private readonly IDocumentCategoryRepository _categories;

    public GetWorkflowQueryHandler(
        IWorkflowRepository workflow,
        IDocumentVersionRepository versions,
        IDocumentRepository documents,
        IDocumentCategoryRepository categories)
    {
        _workflow = workflow;
        _versions = versions;
        _documents = documents;
        _categories = categories;
    }

    public async Task<WorkflowInstanceDto?> Handle(GetWorkflowQuery request, CancellationToken ct)
    {
        var version = await _versions.GetByIdAsync(request.VersionId, ct)
                      ?? throw new NotFoundException("DocumentVersion", request.VersionId);

        if (version.DocumentId != request.DocumentId)
            throw new NotFoundException("DocumentVersion", request.VersionId);

        var latest = await _workflow.GetLatestInstanceForVersionAsync(request.VersionId, ct);
        if (latest is null)
        {
            // NEW: Return preview from template if available
            var doc = await _documents.GetByIdAsync(request.DocumentId, ct);
            if (doc?.CategoryId == null) return null;

            var category = await _categories.GetByIdAsync(doc.CategoryId, ct);
            if (category?.WorkflowTemplate == null) return null;

            var previewSteps = category.WorkflowTemplate.Steps
                .OrderBy(s => s.StepOrder)
                .Select(s => new WorkflowStepInstanceDto(
                    s.StepOrder,
                    s.Name,
                    s.RequiredRole?.Name ?? string.Empty,
                    s.QuorumType.ToString(),
                    "Pending",
                    new List<ApprovalRecordDto>()))
                .ToList();

            return new WorkflowInstanceDto(
                null,
                "Draft",
                null,
                null,
                null,
                previewSteps);
        }

        var instance = await _workflow.GetInstanceWithStepsAsync(latest.Id, ct);
        if (instance is null) return null;

        var steps = instance.StepInstances
            .OrderBy(s => s.StepOrder)
            .Select(s =>
            {
                var approvals = s.ApprovalRecords.Select(r => new ApprovalRecordDto(
                    r.ActorId,
                    r.Actor?.DisplayName ?? r.ActorId.ToString(),
                    r.Action.ToString(),
                    r.Comment,
                    r.CreatedAt)).ToList();

                return new WorkflowStepInstanceDto(
                    s.StepOrder,
                    s.Step?.Name ?? string.Empty,
                    s.Step?.RequiredRole?.Name ?? string.Empty,
                    s.Step?.QuorumType.ToString() ?? string.Empty,
                    s.State.ToString(),
                    approvals);
            })
            .ToList();

        return new WorkflowInstanceDto(
            instance.Id,
            instance.State.ToString(),
            instance.StartedAt,
            instance.CompletedAt,
            instance.CurrentStepOrder,
            steps);
    }

}
