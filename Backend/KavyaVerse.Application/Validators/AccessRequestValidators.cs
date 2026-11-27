using FluentValidation;
using KavyaVerse.Application.DTOs.AccessRequests;

namespace KavyaVerse.Application.Validators;

public class CreateAccessRequestValidator : AbstractValidator<CreateAccessRequestDto>
{
    public CreateAccessRequestValidator()
    {
        RuleFor(x => x.PoemId)
            .GreaterThan(0).WithMessage("A valid PoemId is required.");

        RuleFor(x => x.Message)
            .MaximumLength(500).WithMessage("Request message cannot exceed 500 characters.");
    }
}

public class AccessDecisionValidator : AbstractValidator<AccessDecisionDto>
{
    public AccessDecisionValidator()
    {
        RuleFor(x => x.DecisionNote)
            .MaximumLength(500).WithMessage("Decision note cannot exceed 500 characters.");
    }
}
