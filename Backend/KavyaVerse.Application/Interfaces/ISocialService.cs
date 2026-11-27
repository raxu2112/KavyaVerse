using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Poems;
using KavyaVerse.Application.DTOs.Social;

namespace KavyaVerse.Application.Interfaces;

public interface ISocialService
{
    Task<LikeToggleResultDto> LikePoemAsync(int poemId, int userId, CancellationToken cancellationToken = default);
    Task<LikeToggleResultDto> UnlikePoemAsync(int poemId, int userId, CancellationToken cancellationToken = default);

    Task<BookmarkToggleResultDto> BookmarkPoemAsync(int poemId, int userId, CancellationToken cancellationToken = default);
    Task<BookmarkToggleResultDto> RemoveBookmarkAsync(int poemId, int userId, CancellationToken cancellationToken = default);
    Task<PagedResult<PoemSummaryDto>> GetMyBookmarksAsync(int userId, PaginationQuery query, CancellationToken cancellationToken = default);

    Task<FollowToggleResultDto> FollowUserAsync(int targetUserId, int followerId, CancellationToken cancellationToken = default);
    Task<FollowToggleResultDto> UnfollowUserAsync(int targetUserId, int followerId, CancellationToken cancellationToken = default);

    Task<PagedResult<CommentDto>> GetPoemCommentsAsync(int poemId, int? currentUserId, string? unlistedToken, PaginationQuery query, CancellationToken cancellationToken = default);
    Task<CommentDto> AddCommentAsync(int poemId, int userId, CreateCommentRequestDto request, CancellationToken cancellationToken = default);
    Task<CommentDto> UpdateCommentAsync(int poemId, int commentId, int userId, UpdateCommentRequestDto request, CancellationToken cancellationToken = default);
    Task DeleteCommentAsync(int poemId, int commentId, int userId, CancellationToken cancellationToken = default);

    Task<PagedResult<NotificationDto>> GetNotificationsAsync(int userId, NotificationQueryDto query, CancellationToken cancellationToken = default);
    Task<int> GetUnreadNotificationCountAsync(int userId, CancellationToken cancellationToken = default);
    Task MarkNotificationReadAsync(int notificationId, int userId, CancellationToken cancellationToken = default);
    Task MarkAllNotificationsReadAsync(int userId, CancellationToken cancellationToken = default);

    Task SubmitReportAsync(int reporterId, CreateReportRequestDto request, CancellationToken cancellationToken = default);
}
