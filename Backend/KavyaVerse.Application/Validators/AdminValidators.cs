using FluentValidation;
using KavyaVerse.Application.DTOs.Admin;

namespace KavyaVerse.Application.Validators;

public class UpsertCategoryRequestValidator : AbstractValidator<UpsertCategoryRequestDto>
{
    public UpsertCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(80);
        RuleFor(x => x.Description).MaximumLength(400);
        RuleFor(x => x.IconName).MaximumLength(60);
    }
}

public class CreateTagRequestValidator : AbstractValidator<CreateTagRequestDto>
{
    public CreateTagRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(60);
    }
}

public class ResolveReportRequestValidator : AbstractValidator<ResolveReportRequestDto>
{
    public ResolveReportRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.ResolutionNote).MaximumLength(1000);
    }
}

public class WebsiteSettingsValidator : AbstractValidator<WebsiteSettingsDto>
{
    public WebsiteSettingsValidator()
    {
        RuleFor(x => x.SiteName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Tagline).NotEmpty().MaximumLength(250);
        RuleFor(x => x.ContactEmail).NotEmpty().EmailAddress().MaximumLength(160);
        RuleFor(x => x.MaxUploadSizeMb).InclusiveBetween(1, 50);
    }
}
