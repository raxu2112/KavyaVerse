using FluentValidation;
using KavyaVerse.API.Extensions;
using KavyaVerse.API.Filters;
using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Users;
using KavyaVerse.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KavyaVerse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserProfileService _profileService;
    private readonly IAvatarStorageService _avatarStorageService;
    private readonly IPoemService _poemService;
    private readonly ISocialService _socialService;
    private readonly IValidator<UpdateProfileRequestDto> _profileValidator;
    private readonly IValidator<UpdateUserSettingsRequestDto> _settingsValidator;

    public UsersController(
        IUserProfileService profileService,
        IAvatarStorageService avatarStorageService,
        IPoemService poemService,
        ISocialService socialService,
        IValidator<UpdateProfileRequestDto> profileValidator,
        IValidator<UpdateUserSettingsRequestDto> settingsValidator)
    {
        _profileService = profileService;
        _avatarStorageService = avatarStorageService;
        _poemService = poemService;
        _socialService = socialService;
        _profileValidator = profileValidator;
        _settingsValidator = settingsValidator;
    }

    public class UpdateProfileFormModel
    {
        public string FullName { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public bool RemoveAvatar { get; set; }
        public IFormFile? ProfilePicture { get; set; }
    }

    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> GetOwnProfile(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var profile = await _profileService.GetOwnProfileAsync(userId, cancellationToken);
        return Ok(ApiResponse<UserProfileDto>.Ok(profile));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPut("profile")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateOwnProfile([FromForm] UpdateProfileFormModel form, CancellationToken cancellationToken)
    {
        var dto = new UpdateProfileRequestDto
        {
            FullName = form.FullName,
            Bio = form.Bio,
            RemoveAvatar = form.RemoveAvatar
        };

        await _profileValidator.ValidateAndThrowAsync(dto, cancellationToken);

        await using var avatarStream = form.ProfilePicture is not null && form.ProfilePicture.Length > 0
            ? form.ProfilePicture.OpenReadStream()
            : null;

        var avatarInput = avatarStream is not null && form.ProfilePicture is not null
            ? new FileUploadInput(avatarStream, form.ProfilePicture.FileName, form.ProfilePicture.ContentType, form.ProfilePicture.Length)
            : null;

        var userId = User.GetRequiredUserId();
        var updated = await _profileService.UpdateOwnProfileAsync(
            userId,
            dto,
            avatarInput,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<UserProfileDto>.Ok(updated, "Profile updated successfully."));
    }

    [Authorize]
    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings([FromBody] UpdateUserSettingsRequestDto request, CancellationToken cancellationToken)
    {
        await _settingsValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = User.GetRequiredUserId();
        var updated = await _profileService.UpdateSettingsAsync(userId, request, cancellationToken);
        return Ok(ApiResponse<UserSettingsDto>.Ok(updated, "Settings updated successfully."));
    }

    [AllowAnonymous]
    [HttpGet("writers")]
    public async Task<IActionResult> GetPublicWriters(
        [FromQuery] string? search,
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        var writers = await _poemService.GetPublicWritersAsync(search, pagination, cancellationToken);
        return Ok(ApiResponse<PagedResult<Application.DTOs.Poems.PopularWriterDto>>.Ok(writers));
    }

    [AllowAnonymous]
    [HttpGet("{username}/poems")]
    public async Task<IActionResult> GetWriterPublicPoems(
        string username,
        [FromQuery] PaginationQuery pagination,
        [FromQuery] string? filter,
        CancellationToken cancellationToken)
    {
        var poems = await _poemService.GetWriterPublicPoemsAsync(username, pagination, filter, cancellationToken);
        return Ok(ApiResponse<PagedResult<Application.DTOs.Poems.PoemSummaryDto>>.Ok(poems));
    }

    [AllowAnonymous]
    [HttpGet("{username}")]
    public async Task<IActionResult> GetPublicProfile(string username, CancellationToken cancellationToken)
    {
        var currentUserId = User.TryGetUserId();
        var profile = await _profileService.GetPublicProfileByUsernameAsync(username, currentUserId, cancellationToken);
        return Ok(ApiResponse<PublicWriterProfileDto>.Ok(profile));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPost("{id:int}/follow")]
    public async Task<IActionResult> FollowUser(int id, CancellationToken cancellationToken)
    {
        var result = await _socialService.FollowUserAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<Application.DTOs.Social.FollowToggleResultDto>.Ok(result, "Following writer."));
    }

    [Authorize]
    [HttpDelete("{id:int}/follow")]
    public async Task<IActionResult> UnfollowUser(int id, CancellationToken cancellationToken)
    {
        var result = await _socialService.UnfollowUserAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<Application.DTOs.Social.FollowToggleResultDto>.Ok(result, "Unfollowed writer."));
    }

    [AllowAnonymous]
    [HttpGet("avatars/{fileName}")]
    public async Task<IActionResult> GetAvatar(string fileName, CancellationToken cancellationToken)
    {
        var result = await _avatarStorageService.OpenAvatarAsync(fileName, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        return File(result.Value.Stream, result.Value.ContentType);
    }
}
