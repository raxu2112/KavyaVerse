using KavyaVerse.Application.Common;
using KavyaVerse.Core.Enums;

namespace KavyaVerse.Application.DTOs.Social;

public class LikeToggleResultDto
{
    public int PoemId { get; set; }
    public bool IsLiked { get; set; }
    public int LikeCount { get; set; }
}

public class BookmarkToggleResultDto
{
    public int PoemId { get; set; }
    public bool IsBookmarked { get; set; }
}

public class FollowToggleResultDto
{
    public int TargetUserId { get; set; }
    public bool IsFollowing { get; set; }
    public int FollowersCount { get; set; }
}

public class CreateCommentRequestDto
{
    public string Content { get; set; } = string.Empty;
    public int? ParentCommentId { get; set; }
}

public class UpdateCommentRequestDto
{
    public string Content { get; set; } = string.Empty;
}

public class CommentDto
{
    public int Id { get; set; }
    public int PoemId { get; set; }
    public int UserId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorUsername { get; set; } = string.Empty;
    public string? AuthorAvatarUrl { get; set; }
    public int? ParentCommentId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsEdited { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class NotificationDto
{
    public int Id { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ReferenceType { get; set; }
    public int? ReferenceId { get; set; }
    public string? ActionUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? ActorUsername { get; set; }
    public string? ActorName { get; set; }
}

public class CreateReportRequestDto
{
    public ReportTargetType TargetType { get; set; }
    public int? TargetPoemId { get; set; }
    public int? TargetCommentId { get; set; }
    public int? TargetUserId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
}

public class NotificationQueryDto : PaginationQuery
{
    public bool UnreadOnly { get; set; }
}
