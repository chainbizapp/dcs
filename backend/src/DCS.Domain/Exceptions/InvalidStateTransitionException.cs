using DCS.Domain.Enums;

namespace DCS.Domain.Exceptions;

public sealed class InvalidStateTransitionException : DomainException
{
    public InvalidStateTransitionException(DocumentState from, DocumentState to)
        : base($"Invalid document state transition: {from} → {to}.") { }

    public InvalidStateTransitionException(DocumentState from, WorkflowAction action)
        : base($"Action '{action}' is not valid when document is in state '{from}'.") { }
}
