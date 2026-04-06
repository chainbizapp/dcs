using DCS.Domain;
using DCS.Domain.Enums;
using DCS.Domain.Exceptions;
using FluentAssertions;

namespace DCS.Domain.Tests.StateMachine;

public class DocumentStateMachineTests
{
    // ─── Valid transitions ────────────────────────────────────────────────────

    [Theory]
    [InlineData(DocumentState.Draft,     WorkflowAction.SubmitForReview,    DocumentState.InReview)]
    [InlineData(DocumentState.InReview,  WorkflowAction.SendBackForRevision, DocumentState.Draft)]
    [InlineData(DocumentState.InReview,  WorkflowAction.Approve,            DocumentState.Approved)]
    [InlineData(DocumentState.InReview,  WorkflowAction.Reject,             DocumentState.Rejected)]
    [InlineData(DocumentState.Rejected,  WorkflowAction.ReturnToDraft,      DocumentState.Draft)]
    [InlineData(DocumentState.Approved,  WorkflowAction.MarkEffective,      DocumentState.Effective)]
    [InlineData(DocumentState.Effective, WorkflowAction.MarkObsolete,       DocumentState.Obsolete)]
    [InlineData(DocumentState.Obsolete,  WorkflowAction.Archive,            DocumentState.Archived)]
    public void Transition_ValidAction_ReturnsExpectedState(
        DocumentState from, WorkflowAction action, DocumentState expected)
    {
        DocumentStateMachine.Transition(from, action).Should().Be(expected);
    }

    // ─── Invalid transitions ──────────────────────────────────────────────────

    [Theory]
    [InlineData(DocumentState.Draft,     WorkflowAction.Approve)]
    [InlineData(DocumentState.Draft,     WorkflowAction.Reject)]
    [InlineData(DocumentState.Draft,     WorkflowAction.MarkEffective)]
    [InlineData(DocumentState.InReview,  WorkflowAction.MarkEffective)]
    [InlineData(DocumentState.Approved,  WorkflowAction.Reject)]
    [InlineData(DocumentState.Effective, WorkflowAction.Approve)]
    [InlineData(DocumentState.Archived,  WorkflowAction.SubmitForReview)]
    [InlineData(DocumentState.Rejected,  WorkflowAction.Approve)]
    public void Transition_InvalidAction_ThrowsInvalidStateTransitionException(
        DocumentState from, WorkflowAction action)
    {
        var act = () => DocumentStateMachine.Transition(from, action);
        act.Should().Throw<InvalidStateTransitionException>();
    }

    // ─── CanTransition ────────────────────────────────────────────────────────

    [Fact]
    public void CanTransition_ValidAction_ReturnsTrue()
    {
        DocumentStateMachine.CanTransition(DocumentState.Draft, WorkflowAction.SubmitForReview)
            .Should().BeTrue();
    }

    [Fact]
    public void CanTransition_InvalidAction_ReturnsFalse()
    {
        DocumentStateMachine.CanTransition(DocumentState.Draft, WorkflowAction.Approve)
            .Should().BeFalse();
    }

    // ─── ValidActionsFor ─────────────────────────────────────────────────────

    [Fact]
    public void ValidActionsFor_Draft_ContainsOnlySubmitForReview()
    {
        var actions = DocumentStateMachine.ValidActionsFor(DocumentState.Draft);
        actions.Should().ContainSingle().Which.Should().Be(WorkflowAction.SubmitForReview);
    }

    [Fact]
    public void ValidActionsFor_InReview_ContainsApproveRejectSendBack()
    {
        var actions = DocumentStateMachine.ValidActionsFor(DocumentState.InReview);
        actions.Should().BeEquivalentTo(new[]
        {
            WorkflowAction.SendBackForRevision,
            WorkflowAction.Approve,
            WorkflowAction.Reject,
        });
    }

    [Fact]
    public void ValidActionsFor_Archived_IsEmpty()
    {
        DocumentStateMachine.ValidActionsFor(DocumentState.Archived).Should().BeEmpty();
    }
}
