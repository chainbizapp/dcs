using FluentValidation;

namespace DCS.Application.Documents.Commands.UploadVersion;

public class UploadVersionCommandValidator : AbstractValidator<UploadVersionCommand>
{
    private static readonly string[] ValidTypes = ["major", "minor"];

    public UploadVersionCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();

        RuleFor(x => x.FileContent)
            .NotNull()
            .WithMessage("File content is required.");

        RuleFor(x => x.FileName)
            .NotEmpty()
            .MaximumLength(500);

        RuleFor(x => x.ContentType)
            .NotEmpty();

        RuleFor(x => x.VersionType)
            .NotEmpty()
            .Must(t => ValidTypes.Contains(t.ToLowerInvariant()))
            .WithMessage("versionType must be 'major' or 'minor'.");
    }
}
