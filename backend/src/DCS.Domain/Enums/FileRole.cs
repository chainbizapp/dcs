namespace DCS.Domain.Enums;

public enum FileRole
{
    /// <summary>The original author file (e.g. .docx). Used as the basis for the next version.</summary>
    Source = 0,

    /// <summary>Immutable PDF generated on submit-for-review. This is what approvers see and sign off on.</summary>
    ReviewCopy = 1,
}
