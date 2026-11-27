using FluentValidation;
using KavyaVerse.Application.DTOs.Social;
using KavyaVerse.Core.Enums;

namespace KavyaVerse.Application.Validators;

public class CreateCommentRequestValidator : AbstractValidator<CreateCommentRequestDto>
{
    public CreateCommentRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Comment cannot be empty.")
            .MinimumLength(2).WithMessage("Comment must be at least 2 characters.")
            .MaximumLength(2000).WithMessage("Comment cannot exceed 2000 characters.");
    }
}

public class UpdateCommentRequestValidator : AbstractValidator<UpdateCommentRequestDto>
{
    public UpdateCommentRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Comment cannot be empty.")
            .MinimumLength(2).WithMessage("Comment must be at least 2 characters.")
            .MaximumLength(2000).WithMessage("Comment cannot exceed 2000 characters.");
    }
}

public class CreateReportRequestValidator : AbstractValidator<CreateReportRequestDto>
{
    public CreateReportRequestValidator()
    {
        RuleFor(x => x.TargetType).IsInEnum();

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Please provide a reason for reporting.")
            .MinimumLength(3)
            .MaximumLength(160);

        RuleFor(x => x.Details).MaximumLength(1500);

        RuleFor(x => x).Must(x =>
            (x.TargetType == ReportTargetType.Poem && x.TargetPoemId > 0) ||
            (x.TargetType == ReportTargetType.Comment && x.TargetCommentId > 0) ||
            (x.TargetType == ReportTargetType.User && x.TargetUserId > 0))
            .WithMessage("Target identifier must match the selected report target type.");
    }
}
