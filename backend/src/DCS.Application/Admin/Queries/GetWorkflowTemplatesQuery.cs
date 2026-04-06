using DCS.Application.Admin.Commands;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Queries;

public record GetWorkflowTemplatesQuery : IRequest<List<WorkflowTemplateAdminDto>>;

public class GetWorkflowTemplatesQueryHandler : IRequestHandler<GetWorkflowTemplatesQuery, List<WorkflowTemplateAdminDto>>
{
    private readonly IWorkflowRepository _workflow;

    public GetWorkflowTemplatesQueryHandler(IWorkflowRepository workflow) => _workflow = workflow;

    public async Task<List<WorkflowTemplateAdminDto>> Handle(GetWorkflowTemplatesQuery request, CancellationToken ct)
    {
        var templates = await _workflow.ListTemplatesAsync(ct);
        return templates.Select(t => new WorkflowTemplateAdminDto(
            t.Id,
            t.Name,
            t.Description,
            t.Steps.OrderBy(s => s.StepOrder)
                   .Select(s => new WorkflowStepAdminDto(
                       s.Id,
                       s.StepOrder,
                       s.Name,
                       s.RequiredRoleId,
                       s.RequiredRole?.Name ?? string.Empty,
                       s.QuorumType))
                   .ToList()
        )).ToList();
    }
}
