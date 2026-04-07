using DCS.Application.Common;
using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Commands;

public record UpdateWorkflowTemplateCommand(
    Guid    Id,
    string  Name,
    string? Description,
    List<WorkflowStepInput> Steps
) : IRequest, IRequiresPermission
{
    public IReadOnlyList<string> RequiredPermissions => ["admin:all"];
}

public class UpdateWorkflowTemplateCommandHandler : IRequestHandler<UpdateWorkflowTemplateCommand>
{
    private readonly IWorkflowRepository _workflow;
    private readonly IUnitOfWork         _uow;

    public UpdateWorkflowTemplateCommandHandler(IWorkflowRepository workflow, IUnitOfWork uow)
    {
        _workflow = workflow;
        _uow      = uow;
    }

    public async Task Handle(UpdateWorkflowTemplateCommand request, CancellationToken ct)
    {
        var template = await _workflow.GetTemplateByIdAsync(request.Id, ct)
            ?? throw new KeyNotFoundException($"Workflow template {request.Id} not found.");

        template.Update(request.Name, request.Description);
        await _workflow.UpdateTemplateAsync(template, ct);

        // Replace steps: remove all existing, insert new set
        await _workflow.RemoveAllStepsAsync(request.Id, ct);
        await _uow.SaveChangesAsync(ct);

        foreach (var s in request.Steps.OrderBy(s => s.StepOrder))
        {
            var step = WorkflowStep.Create(request.Id, s.StepOrder, s.Name, s.RequiredRoleId, s.QuorumType);
            await _workflow.AddWorkflowStepAsync(step, ct);
        }

        await _uow.SaveChangesAsync(ct);
    }
}
