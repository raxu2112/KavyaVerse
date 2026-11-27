using FluentValidation;
using KavyaVerse.API.Extensions;
using KavyaVerse.API.Filters;
using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Poems;
using KavyaVerse.Application.DTOs.Social;
using KavyaVerse.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace KavyaVerse.API.Controllers;

[ApiController]
[Route("api/poems")]
public class PoemSocialController : ControllerBase
{
    private readonly ISocialService _socialService;
    private readonly IValidator<CreateCommentRequestDto> _createCommentValidator;
    private readonly IValidator<UpdateCommentRequestDto> _updateCommentValidator;

    public PoemSocialController(
        ISocialService socialService,
        IValidator<CreateCommentRequestDto> createCommentValidator,
        IValidator<UpdateCommentRequestDto> updateCommentValidator)
    {
        _socialService = socialService;
        _createCommentValidator = createCommentValidator;
        _updateCommentValidator = updateCommentValidator;
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPost("{id:int}/like")]
    public async Task<IActionResult> Like(int id, CancellationToken cancellationToken)
    {
        var result = await _socialService.LikePoemAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<LikeToggleResultDto>.Ok(result, "Poem liked."));
    }

    [Authorize]
    [HttpDelete("{id:int}/like")]
    public async Task<IActionResult> Unlike(int id, CancellationToken cancellationToken)
    {
        var result = await _socialService.UnlikePoemAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<LikeToggleResultDto>.Ok(result, "Like removed."));
    }

    [Authorize]
    [HttpPost("{id:int}/bookmark")]
    public async Task<IActionResult> Bookmark(int id, CancellationToken cancellationToken)
    {
        var result = await _socialService.BookmarkPoemAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<BookmarkToggleResultDto>.Ok(result, "Saved to Favorites."));
    }

    [Authorize]
    [HttpDelete("{id:int}/bookmark")]
    public async Task<IActionResult> RemoveBookmark(int id, CancellationToken cancellationToken)
    {
        var result = await _socialService.RemoveBookmarkAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<BookmarkToggleResultDto>.Ok(result, "Removed from Favorites."));
    }

    [Authorize]
    [HttpGet("bookmarks")]
    public async Task<IActionResult> GetMyBookmarks([FromQuery] PaginationQuery pagination, CancellationToken cancellationToken)
    {
        var result = await _socialService.GetMyBookmarksAsync(User.GetRequiredUserId(), pagination, cancellationToken);
        return Ok(ApiResponse<PagedResult<PoemSummaryDto>>.Ok(result));
    }

    [AllowAnonymous]
    [HttpGet("{id:int}/comments")]
    public async Task<IActionResult> GetComments(int id, [FromQuery] string? token, [FromQuery] PaginationQuery pagination, CancellationToken cancellationToken)
    {
        var result = await _socialService.GetPoemCommentsAsync(id, User.TryGetUserId(), token, pagination, cancellationToken);
        return Ok(ApiResponse<PagedResult<CommentDto>>.Ok(result));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [EnableRateLimiting("SocialPolicy")]
    [HttpPost("{id:int}/comments")]
    public async Task<IActionResult> AddComment(int id, [FromBody] CreateCommentRequestDto request, CancellationToken cancellationToken)
    {
        await _createCommentValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _socialService.AddCommentAsync(id, User.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<CommentDto>.Ok(created, "Comment posted."));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPut("{id:int}/comments/{commentId:int}")]
    public async Task<IActionResult> UpdateComment(int id, int commentId, [FromBody] UpdateCommentRequestDto request, CancellationToken cancellationToken)
    {
        await _updateCommentValidator.ValidateAndThrowAsync(request, cancellationToken);
        var updated = await _socialService.UpdateCommentAsync(id, commentId, User.GetRequiredUserId(), request, cancellationToken);
        return Ok(ApiResponse<CommentDto>.Ok(updated, "Comment updated."));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpDelete("{id:int}/comments/{commentId:int}")]
    public async Task<IActionResult> DeleteComment(int id, int commentId, CancellationToken cancellationToken)
    {
        await _socialService.DeleteCommentAsync(id, commentId, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Comment deleted."));
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly ISocialService _socialService;

    public NotificationsController(ISocialService socialService)
    {
        _socialService = socialService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] NotificationQueryDto query, CancellationToken cancellationToken)
    {
        var result = await _socialService.GetNotificationsAsync(User.GetRequiredUserId(), query, cancellationToken);
        return Ok(ApiResponse<PagedResult<NotificationDto>>.Ok(result));
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        var count = await _socialService.GetUnreadNotificationCountAsync(User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { unreadCount = count }));
    }

    [HttpPatch("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken cancellationToken)
    {
        await _socialService.MarkNotificationReadAsync(id, User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "Notification marked as read."));
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        await _socialService.MarkAllNotificationsReadAsync(User.GetRequiredUserId(), cancellationToken);
        return Ok(ApiResponse<object?>.Ok(null, "All notifications marked as read."));
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly ISocialService _socialService;
    private readonly IValidator<CreateReportRequestDto> _validator;

    public ReportsController(ISocialService socialService, IValidator<CreateReportRequestDto> validator)
    {
        _socialService = socialService;
        _validator = validator;
    }

    [HttpPost]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [EnableRateLimiting("SocialPolicy")]
    public async Task<IActionResult> Submit([FromBody] CreateReportRequestDto request, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        await _socialService.SubmitReportAsync(User.GetRequiredUserId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<object?>.Ok(null, "Report submitted to moderators. Thank you for helping keep KavyaVerse safe."));
    }
}
