using FluentValidation;

namespace DCS.Application.Documents.Commands.SubmitForReview;

public class SubmitForReviewCommandValidator : AbstractValidator<SubmitForReviewCommand>
{
    public SubmitForReviewCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.VersionId).NotEmpty();
    }
}
