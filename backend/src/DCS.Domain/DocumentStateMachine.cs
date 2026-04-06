using DCS.Domain.Enums;
using DCS.Domain.Exceptions;

namespace DCS.Domain;

/// <summary>
/// Hand-rolled domain state machine for document lifecycle transitions.
/// Pure domain service — no infrastructure dependencies.
/// </summary>
public static class DocumentStateMachine
{
    /// <summary>
    /// Valid state transitions keyed by (currentState, action).
    /// </summary>
    private static readonly Dictionary<(DocumentState State, WorkflowAction Action), DocumentState> Transitions = new()
    {
        [(DocumentState.Draft,     WorkflowAction.SubmitForReview)]    = DocumentState.InReview,
        [(DocumentState.InReview,  WorkflowAction.SendBackForRevision)] = DocumentState.Draft,
        [(DocumentState.InReview,  WorkflowAction.Approve)]            = DocumentState.Approved,
        [(DocumentState.InReview,  WorkflowAction.Reject)]             = DocumentState.Rejected,
        [(DocumentState.Rejected,  WorkflowAction.ReturnToDraft)]      = DocumentState.Draft,
        [(DocumentState.Approved,  WorkflowAction.MarkEffective)]      = DocumentState.Effective,
        [(DocumentState.Effective, WorkflowAction.MarkObsolete)]       = DocumentState.Obsolete,
        [(DocumentState.Obsolete,  WorkflowAction.Archive)]            = DocumentState.Archived,
    };

    /// <summary>
    /// Returns the resulting state after applying <paramref name="action"/> to
    /// <paramref name="currentState"/>, or throws <see cref="InvalidStateTransitionException"/>.
    /// </summary>
    public static DocumentState Transition(DocumentState currentState, WorkflowAction action)
    {
        if (Transitions.TryGetValue((currentState, action), out var nextState))
            return nextState;

        throw new InvalidStateTransitionException(currentState, action);
    }

    /// <summary>Returns true when the given action is valid from the current state.</summary>
    public static bool CanTransition(DocumentState currentState, WorkflowAction action)
        => Transitions.ContainsKey((currentState, action));

    /// <summary>All actions valid from the given state.</summary>
    public static IReadOnlyList<WorkflowAction> ValidActionsFor(DocumentState state)
        => Transitions.Keys
                      .Where(k => k.State == state)
                      .Select(k => k.Action)
                      .ToList();
}
