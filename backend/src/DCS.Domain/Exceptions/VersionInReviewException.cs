namespace DCS.Domain.Exceptions;

public sealed class VersionInReviewException : DomainException
{
    public VersionInReviewException(Guid documentId)
        : base($"Document '{documentId}' already has a version in review. Complete or recall the active review before submitting a new version.") { }
}
