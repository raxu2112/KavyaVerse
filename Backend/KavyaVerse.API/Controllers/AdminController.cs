using FluentValidation;
using KavyaVerse.API.Extensions;
using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Admin;
using KavyaVerse.Application.Interfaces;
using KavyaVerse.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace KavyaVerse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = RoleNames.Admin)]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IValidator<UpsertCategoryRequestDto> _categoryValidator;
    private readonly IValidator<CreateTagRequestDto> _tagValidator;
    private readonly IValidator<ResolveReportRequestDto> _reportValidator;
    private readonly IValidator<WebsiteSettingsDto> _settingsValidator;

    public AdminController(
        IAdminService adminService,
        IValidator<UpsertCategoryRequestDto> categoryValidator,
        IValidator<CreateTagRequestDto> tagValidator,
        IValidator<ResolveReportRequestDto> reportValidator,
        IValidator<WebsiteSettingsDto> settingsValidator)
    {
        _adminService = adminService;
        _categoryValidator = categoryValidator;
        _tagValidator = tagValidator;
        _reportValidator = reportValidator;
        _settingsValidator = settingsValidator;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardStats(CancellationToken cancellationToken)
    {
        var data = await _adminService.GetDashboardAsync(cancellationToken);
        return Ok(ApiResponse<AdminDashboardDto>.Ok(data, "Admin dashboard metrics fetched."));
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers([FromQuery] AdminUsersQueryDto query, CancellationToken cancellationToken)
    {
        var data = await _adminService.GetUsersAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminUserItemDto>>.Ok(data));
    }

    [HttpPut("users/{id:int}/status")]
    public async Task<IActionResult> UpdateUserStatus(int id, [FromBody] UpdateUserStatusRequestDto request, CancellationToken cancellationToken)
    {
        var updated = await _adminService.UpdateUserStatusAsync(
            id,
            User.GetRequiredUserId(),
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<AdminUserItemDto>.Ok(updated, "User status updated."));
    }

    [HttpGet("poems")]
    public async Task<IActionResult> GetPoems([FromQuery] AdminPoemsQueryDto query, CancellationToken cancellationToken)
    {
        var data = await _adminService.GetPoemsAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminPoemItemDto>>.Ok(data));
    }

    [HttpPatch("poems/{id:int}/feature")]
    public async Task<IActionResult> ToggleFeaturePoem(int id, [FromBody] ToggleFeaturePoemRequestDto request, CancellationToken cancellationToken)
    {
        await _adminService.ToggleFeaturePoemAsync(id, User.GetRequiredUserId(), request.IsFeatured, cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Featured state updated."));
    }

    [HttpDelete("poems/{id:int}")]
    public async Task<IActionResult> RemovePoem(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RemovePoemRequestDto? request = null, CancellationToken cancellationToken = default)
    {
        await _adminService.RemovePoemAsync(
            id,
            User.GetRequiredUserId(),
            request?.Reason,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<object?>.Ok(null, "Poem removed by moderation."));
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var data = await _adminService.GetCategoriesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<AdminCategoryItemDto>>.Ok(data));
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory([FromBody] UpsertCategoryRequestDto request, CancellationToken cancellationToken)
    {
        await _categoryValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _adminService.CreateCategoryAsync(request, User.GetRequiredUserId(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<AdminCategoryItemDto>.Ok(created, "Category created."));
    }

    [HttpPut("categories/{id:int}")]
    public async Task<IActionResult> UpdateCategory(int id, [FromBody] UpsertCategoryRequestDto request, CancellationToken cancellationToken)
    {
        await _categoryValidator.ValidateAndThrowAsync(request, cancellationToken);
        var updated = await _adminService.UpdateCategoryAsync(id, request, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<AdminCategoryItemDto>.Ok(updated, "Category updated."));
    }

    [HttpDelete("categories/{id:int}")]
    public async Task<IActionResult> DeleteCategory(int id, CancellationToken cancellationToken)
    {
        await _adminService.DeleteCategoryAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Category removed."));
    }

    [HttpGet("tags")]
    public async Task<IActionResult> GetTags(CancellationToken cancellationToken)
    {
        var data = await _adminService.GetTagsAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<AdminTagItemDto>>.Ok(data));
    }

    [HttpPost("tags")]
    public async Task<IActionResult> CreateTag([FromBody] CreateTagRequestDto request, CancellationToken cancellationToken)
    {
        await _tagValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _adminService.CreateTagAsync(request, User.GetRequiredUserId(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<AdminTagItemDto>.Ok(created, "Tag created."));
    }

    [HttpDelete("tags/{id:int}")]
    public async Task<IActionResult> DeleteTag(int id, CancellationToken cancellationToken)
    {
        await _adminService.DeleteTagAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Tag deleted."));
    }

    [HttpGet("comments")]
    public async Task<IActionResult> GetComments([FromQuery] PaginationQuery query, CancellationToken cancellationToken)
    {
        var data = await _adminService.GetCommentsAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminCommentItemDto>>.Ok(data));
    }

    [HttpDelete("comments/{id:int}")]
    public async Task<IActionResult> DeleteComment(int id, CancellationToken cancellationToken)
    {
        await _adminService.DeleteCommentAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Comment removed."));
    }

    [HttpGet("reports")]
    public async Task<IActionResult> GetReports([FromQuery] AdminReportsQueryDto query, CancellationToken cancellationToken)
    {
        var data = await _adminService.GetReportsAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminReportItemDto>>.Ok(data));
    }

    [HttpPut("reports/{id:int}/resolve")]
    public async Task<IActionResult> ResolveReport(int id, [FromBody] ResolveReportRequestDto request, CancellationToken cancellationToken)
    {
        await _reportValidator.ValidateAndThrowAsync(request, cancellationToken);
        var updated = await _adminService.ResolveReportAsync(
            id,
            User.GetRequiredUserId(),
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<AdminReportItemDto>.Ok(updated, "Report updated."));
    }

    [HttpGet("uploads")]
    public async Task<IActionResult> GetUploadsAudit([FromQuery] PaginationQuery query, CancellationToken cancellationToken)
    {
        var data = await _adminService.GetUploadsAuditAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminUploadAuditItemDto>>.Ok(data));
    }

    [HttpDelete("uploads/{id:int}")]
    public async Task<IActionResult> RemoveUpload(int id, CancellationToken cancellationToken)
    {
        await _adminService.RemoveUploadAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Uploaded file removed."));
    }

    [HttpGet("access-requests")]
    public async Task<IActionResult> GetAccessRequestsAudit([FromQuery] PaginationQuery query, CancellationToken cancellationToken)
    {
        var data = await _adminService.GetAccessRequestsAuditAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<AdminAccessRequestAuditItemDto>>.Ok(data));
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetWebsiteSettings(CancellationToken cancellationToken)
    {
        var data = await _adminService.GetWebsiteSettingsAsync(cancellationToken);
        return Ok(ApiResponse<WebsiteSettingsDto>.Ok(data));
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateWebsiteSettings([FromBody] WebsiteSettingsDto request, CancellationToken cancellationToken)
    {
        await _settingsValidator.ValidateAndThrowAsync(request, cancellationToken);
        var updated = await _adminService.UpdateWebsiteSettingsAsync(request, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<WebsiteSettingsDto>.Ok(updated, "Website settings saved."));
    }
}
