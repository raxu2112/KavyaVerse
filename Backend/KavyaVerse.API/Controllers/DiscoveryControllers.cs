using FluentValidation;
using KavyaVerse.API.Extensions;
using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Poems;
using KavyaVerse.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KavyaVerse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly IPoemService _poemService;

    public CategoriesController(IPoemService poemService)
    {
        _poemService = poemService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var categories = await _poemService.GetCategoriesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<CategoryDto>>.Ok(categories));
    }

    [AllowAnonymous]
    [HttpGet("tags")]
    public async Task<IActionResult> GetPopularTags([FromQuery] int limit = 30, CancellationToken cancellationToken = default)
    {
        var tags = await _poemService.GetPopularTagsAsync(Math.Clamp(limit, 1, 100), cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<TagDto>>.Ok(tags));
    }
}

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IPoemService _poemService;

    public DashboardController(IPoemService poemService)
    {
        _poemService = poemService;
    }

    [Authorize]
    [HttpGet("writer")]
    public async Task<IActionResult> GetWriterDashboard(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var summary = await _poemService.GetWriterDashboardAsync(userId, cancellationToken);
        return Ok(ApiResponse<WriterDashboardDto>.Ok(summary));
    }
}

[ApiController]
[Route("api/[controller]")]
public class ContactController : ControllerBase
{
    private readonly IPoemService _poemService;
    private readonly IValidator<ContactMessageRequestDto> _validator;

    public ContactController(IPoemService poemService, IValidator<ContactMessageRequestDto> validator)
    {
        _poemService = poemService;
        _validator = validator;
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Submit([FromBody] ContactMessageRequestDto request, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        await _poemService.SubmitContactMessageAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<object?>.Ok(null, "Thank you for reaching out. Your message has been received."));
    }
}
