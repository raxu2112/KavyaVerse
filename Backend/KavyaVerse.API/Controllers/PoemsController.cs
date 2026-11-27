using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using FluentValidation;
using KavyaVerse.API.Extensions;
using KavyaVerse.API.Filters;
using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Poems;
using KavyaVerse.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KavyaVerse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PoemsController : ControllerBase
{
    private readonly IPoemService _poemService;
    private readonly IValidator<CreatePoemRequestDto> _createValidator;
    private readonly IValidator<UpdatePoemRequestDto> _updateValidator;
    private readonly IValidator<UpdateVisibilityRequestDto> _visibilityValidator;

    public PoemsController(
        IPoemService poemService,
        IValidator<CreatePoemRequestDto> createValidator,
        IValidator<UpdatePoemRequestDto> updateValidator,
        IValidator<UpdateVisibilityRequestDto> visibilityValidator)
    {
        _poemService = poemService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _visibilityValidator = visibilityValidator;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetPublicPoems([FromQuery] PoemSearchQueryDto query, CancellationToken cancellationToken)
    {
        var result = await _poemService.GetPublicPoemsAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<PoemSummaryDto>>.Ok(result));
    }

    [AllowAnonymous]
    [HttpGet("home")]
    public async Task<IActionResult> GetHomeFeed(CancellationToken cancellationToken)
    {
        var feed = await _poemService.GetHomeFeedAsync(cancellationToken);
        return Ok(ApiResponse<HomeFeedDto>.Ok(feed));
    }

    [Authorize]
    [HttpGet("mine")]
    public async Task<IActionResult> GetMyPoems([FromQuery] WriterPoemsQueryDto query, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var result = await _poemService.GetMyPoemsAsync(userId, query, cancellationToken);
        return Ok(ApiResponse<PagedResult<PoemSummaryDto>>.Ok(result));
    }

    private const string VisitorCookieName = "kavyaverse_vid";
    private const string VisitorHeaderName = "X-Visitor-Id";
    private static readonly Regex SafeVisitorTokenRegex = new("^[A-Za-z0-9_-]{16,64}$", RegexOptions.Compiled);

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, [FromQuery] string? token, CancellationToken cancellationToken)
    {
        var userId = User.TryGetUserId();
        var viewerHash = ResolveOrSetVisitorHash();
        var detail = await _poemService.GetPoemByIdAsync(id, userId, token, viewerHash, cancellationToken);
        return Ok(ApiResponse<PoemDetailDto>.Ok(detail));
    }

    [AllowAnonymous]
    [HttpGet("slug/{slug}")]
    public async Task<IActionResult> GetBySlug(string slug, [FromQuery] string? token, CancellationToken cancellationToken)
    {
        var userId = User.TryGetUserId();
        var viewerHash = ResolveOrSetVisitorHash();
        var detail = await _poemService.GetPoemBySlugAsync(slug, userId, token, viewerHash, cancellationToken);
        return Ok(ApiResponse<PoemDetailDto>.Ok(detail));
    }

    private string ResolveOrSetVisitorHash()
    {
        var cookieToken = Request.Cookies[VisitorCookieName];
        if (!string.IsNullOrWhiteSpace(cookieToken) && SafeVisitorTokenRegex.IsMatch(cookieToken))
        {
            return ComputeSha256Hex($"vid:{cookieToken}");
        }

        var headerToken = Request.Headers[VisitorHeaderName].ToString();
        var token = !string.IsNullOrWhiteSpace(headerToken) && SafeVisitorTokenRegex.IsMatch(headerToken)
            ? headerToken
            : Guid.NewGuid().ToString("N");

        Response.Cookies.Append(VisitorCookieName, token, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Path = "/api",
            Expires = DateTimeOffset.UtcNow.AddYears(1)
        });

        return ComputeSha256Hex($"vid:{token}");
    }

    private static string ComputeSha256Hex(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePoemRequestDto request, CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = User.GetRequiredUserId();
        var created = await _poemService.CreatePoemAsync(
            userId,
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<PoemDetailDto>.Ok(created, "Poem saved successfully."));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePoemRequestDto request, CancellationToken cancellationToken)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = User.GetRequiredUserId();
        var updated = await _poemService.UpdatePoemAsync(
            id,
            userId,
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<PoemDetailDto>.Ok(updated, "Poem updated successfully."));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPatch("{id:int}/visibility")]
    public async Task<IActionResult> UpdateVisibility(int id, [FromBody] UpdateVisibilityRequestDto request, CancellationToken cancellationToken)
    {
        await _visibilityValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = User.GetRequiredUserId();
        var updated = await _poemService.UpdateVisibilityAsync(
            id,
            userId,
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<PoemDetailDto>.Ok(updated, "Visibility updated."));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPost("{id:int}/publish")]
    public async Task<IActionResult> Publish(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var updated = await _poemService.PublishPoemAsync(
            id,
            userId,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<PoemDetailDto>.Ok(updated, "Poem published successfully."));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPost("{id:int}/unpublish")]
    public async Task<IActionResult> Unpublish(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var updated = await _poemService.UnpublishPoemAsync(
            id,
            userId,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<PoemDetailDto>.Ok(updated, "Poem moved back to drafts."));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPost("{id:int}/archive")]
    public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var updated = await _poemService.ArchivePoemAsync(
            id,
            userId,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<PoemDetailDto>.Ok(updated, "Poem archived."));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        await _poemService.DeletePoemAsync(
            id,
            userId,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<object?>.Ok(null, "Poem deleted successfully."));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPost("{id:int}/cover")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadCover(int id, IFormFile coverImage, CancellationToken cancellationToken)
    {
        if (coverImage is null || coverImage.Length == 0)
        {
            return BadRequest(ApiResponse<object>.Fail("Please select a JPG or PNG cover image."));
        }

        await using var stream = coverImage.OpenReadStream();
        var input = new FileUploadInput(stream, coverImage.FileName, coverImage.ContentType, coverImage.Length);
        var updated = await _poemService.UpdateCoverImageAsync(id, User.GetRequiredUserId(), input, cancellationToken);
        return Ok(ApiResponse<PoemDetailDto>.Ok(updated, "Cover image updated."));
    }

    [AllowAnonymous]
    [HttpGet("covers/{fileName}")]
    public async Task<IActionResult> GetCover(string fileName, CancellationToken cancellationToken)
    {
        var result = await _poemService.OpenCoverImageAsync(fileName, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        return File(result.Value.Stream, result.Value.ContentType);
    }
}
