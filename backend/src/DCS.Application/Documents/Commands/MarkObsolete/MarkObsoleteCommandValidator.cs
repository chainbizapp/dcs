using FluentValidation;

namespace DCS.Application.Documents.Commands.MarkObsolete;

public class MarkObsoleteCommandValidator : AbstractValidator<MarkObsoleteCommand>
{
    public MarkObsoleteCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().WithMessage("A reason is required to mark a document Obsolete.").MaximumLength(2000);
    }
}
