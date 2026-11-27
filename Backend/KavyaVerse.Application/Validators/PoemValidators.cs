using FluentValidation;
using KavyaVerse.Application.DTOs.Poems;

namespace KavyaVerse.Application.Validators;

public class CreatePoemRequestValidator : AbstractValidator<CreatePoemRequestDto>
{
    public CreatePoemRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MinimumLength(2).WithMessage("Title must be at least 2 characters.")
            .MaximumLength(200).WithMessage("Title cannot exceed 200 characters.");

        RuleFor(x => x.ShortDescription)
            .MaximumLength(500).WithMessage("Short description cannot exceed 500 characters.");

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Poem or writing content cannot be empty.")
            .MinimumLength(5).WithMessage("Please write at least 5 characters.");

        RuleFor(x => x.Language)
            .NotEmpty().WithMessage("Language is required.")
            .MaximumLength(40);

        RuleFor(x => x.CategoryId)
            .GreaterThan(0).WithMessage("Please choose a category.");

        RuleFor(x => x.ContentType).IsInEnum();
        RuleFor(x => x.Visibility).IsInEnum();

        RuleFor(x => x.Tags)
            .Must(tags => tags == null || tags.Count <= 10)
            .WithMessage("You can add up to 10 tags per piece.");
    }
}

public class UpdatePoemRequestValidator : AbstractValidator<UpdatePoemRequestDto>
{
    public UpdatePoemRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MinimumLength(2)
            .MaximumLength(200);

        RuleFor(x => x.ShortDescription).MaximumLength(500);

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Content cannot be empty.")
            .MinimumLength(5);

        RuleFor(x => x.Language).NotEmpty().MaximumLength(40);
        RuleFor(x => x.CategoryId).GreaterThan(0).WithMessage("Please choose a category.");
        RuleFor(x => x.ContentType).IsInEnum();
        RuleFor(x => x.Visibility).IsInEnum();
        RuleFor(x => x.Tags).Must(tags => tags == null || tags.Count <= 10).WithMessage("Maximum 10 tags allowed.");
    }
}

public class UpdateVisibilityRequestValidator : AbstractValidator<UpdateVisibilityRequestDto>
{
    public UpdateVisibilityRequestValidator()
    {
        RuleFor(x => x.Visibility).IsInEnum();
    }
}

public class ContactMessageRequestValidator : AbstractValidator<ContactMessageRequestDto>
{
    public ContactMessageRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(160);
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Message).NotEmpty().MinimumLength(10).MaximumLength(3000);
    }
}
