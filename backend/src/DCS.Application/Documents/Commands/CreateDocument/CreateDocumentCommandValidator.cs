using FluentValidation;

namespace DCS.Application.Documents.Commands.CreateDocument;

public class CreateDocumentCommandValidator : AbstractValidator<CreateDocumentCommand>
{
    private static readonly string[] ValidLevels = ["public", "internal", "confidential", "restricted"];

    public CreateDocumentCommandValidator()
    {
        RuleFor(x => x.DocumentCode)
            .MaximumLength(100)
            .Matches(@"^[A-Za-z0-9\-_]+$")
            .When(x => !string.IsNullOrEmpty(x.DocumentCode))
            .WithMessage("Document code may only contain alphanumeric characters, hyphens, and underscores.");

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(500);

        RuleFor(x => x.CategoryId)
            .NotEmpty();

        RuleFor(x => x.ConfidentialityLevel)
            .NotEmpty()
            .Must(l => ValidLevels.Contains(l.ToLowerInvariant()))
            .WithMessage($"Confidentiality level must be one of: {string.Join(", ", ValidLevels)}.");

        RuleFor(x => x.RetentionMonths)
            .GreaterThan(0)
            .When(x => x.RetentionMonths.HasValue);
    }
}
