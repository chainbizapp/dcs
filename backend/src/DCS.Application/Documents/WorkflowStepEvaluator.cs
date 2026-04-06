using DCS.Domain.Entities;
using DCS.Domain.Enums;
using DCS.Domain.Interfaces.Repositories;

namespace DCS.Application.Documents;

/// <summary>
/// Evaluates whether a workflow step is complete after a new ApprovalRecord is submitted,
/// and determines whether the workflow should advance, complete, or reject.
/// Application layer domain service — no infrastructure I/O beyond repository calls.
/// </summary>
public class WorkflowStepEvaluator
{
    private readonly IWorkflowRepository _workflow;
    private readonly IUserRepository     _users;

    public WorkflowStepEvaluator(IWorkflowRepository workflow, IUserRepository users)
    {
        _workflow = workflow;
        _users    = users;
    }

    public enum StepOutcome { Continue, StepComplete, WorkflowComplete, WorkflowRejected }

    /// <summary>
    /// After recording an approval for <paramref name="stepInstance"/>,
    /// evaluates whether the step is complete and what the next state should be.
    /// </summary>
    public async Task<StepOutcome> EvaluateAsync(
        WorkflowStepInstance stepInstance,
        WorkflowInstance     workflowInstance,
        WorkflowTemplate     template,
        CancellationToken    ct = default)
    {
        var records = await _workflow.GetApprovalRecordsForStepAsync(stepInstance.Id, ct);

        // Any rejection immediately terminates the workflow
        if (records.Any(r => r.Action == ApprovalAction.Reject))
            return StepOutcome.WorkflowRejected;

        var approvedCount = records.Count(r => r.Action == ApprovalAction.Approve);

        var step = template.Steps.First(s => s.StepOrder == stepInstance.StepOrder);

        bool isStepComplete = step.QuorumType switch
        {
            QuorumType.AnyOne    => approvedCount >= 1,
            QuorumType.Unanimous => await IsUnanimouslyApprovedAsync(step, approvedCount, ct),
            _                    => false,
        };

        if (!isStepComplete)
            return StepOutcome.Continue;

        // Step is complete — is there a next step?
        var nextStep = template.Steps
                               .Where(s => s.StepOrder > stepInstance.StepOrder)
                               .OrderBy(s => s.StepOrder)
                               .FirstOrDefault();

        return nextStep is null ? StepOutcome.WorkflowComplete : StepOutcome.StepComplete;
    }

    /// <summary>
    /// Returns the next step after the current one, or null if this was the last step.
    /// </summary>
    public WorkflowStep? GetNextStep(WorkflowTemplate template, int currentStepOrder)
        => template.Steps
                   .Where(s => s.StepOrder > currentStepOrder)
                   .OrderBy(s => s.StepOrder)
                   .FirstOrDefault();

    private async Task<bool> IsUnanimouslyApprovedAsync(WorkflowStep step, int approvedCount, CancellationToken ct)
    {
        // Count users holding the required role
        var (usersWithRole, _) = await _users.SearchAsync(
            query: null,
            roleId: step.RequiredRoleId,
            departmentId: null,
            page: 1,
            pageSize: 500,
            ct: ct);

        return usersWithRole.Count > 0 && approvedCount >= usersWithRole.Count;
    }
}
