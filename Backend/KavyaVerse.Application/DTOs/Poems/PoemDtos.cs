using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Uploads;
using KavyaVerse.Core.Enums;

namespace KavyaVerse.Application.DTOs.Poems;

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? IconName { get; set; }
    public int DisplayOrder { get; set; }
    public int PublicPoemCount { get; set; }
}

public class TagDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int UsageCount { get; set; }
}

public class PoemAuthorSummaryDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string? ProfilePictureUrl { get; set; }
    public string? Bio { get; set; }
}

public class PoemSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public string Excerpt { get; set; } = string.Empty;
    public ContentType ContentType { get; set; }
    public string Language { get; set; } = "English";
    public string? CoverImageUrl { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string CategorySlug { get; set; } = string.Empty;
    public PoemAuthorSummaryDto Author { get; set; } = null!;
    public PoemVisibility Visibility { get; set; }
    public PublicationStatus PublicationStatus { get; set; }
    public bool IsFeatured { get; set; }
    public bool AllowComments { get; set; }
    public int ViewCount { get; set; }
    public int LikeCount { get; set; }
    public int CommentCount { get; set; }
    public int ReadingTimeMinutes { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public IReadOnlyList<string> Tags { get; set; } = Array.Empty<string>();
}

public class PoemDetailDto : PoemSummaryDto
{
    public string Content { get; set; } = string.Empty;
    public string? UnlistedToken { get; set; }
    public bool IsAuthor { get; set; }
    public bool IsLikedByCurrentUser { get; set; }
    public bool IsBookmarkedByCurrentUser { get; set; }
    public bool IsFollowingAuthor { get; set; }
    public IReadOnlyList<UploadedFileDto> AttachedFiles { get; set; } = Array.Empty<UploadedFileDto>();
}

/// <summary>
/// Returned with HTTP 403 when an unauthorized user tries to open a Private poem.
/// Intentionally omits poem body, description, tags, files, and comments.
/// </summary>
public class PrivatePoemLockedDto
{
    public int PoemId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorUsername { get; set; } = string.Empty;
    public PoemVisibility Visibility { get; set; } = PoemVisibility.Private;
    public bool IsLocked { get; set; } = true;
    public AccessRequestStatus? CurrentUserRequestStatus { get; set; }
}

public class CreatePoemRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public string Content { get; set; } = string.Empty;
    public ContentType ContentType { get; set; } = ContentType.Kavita;
    public string Language { get; set; } = "English";
    public int CategoryId { get; set; }
    public PoemVisibility Visibility { get; set; } = PoemVisibility.Public;
    public bool PublishImmediately { get; set; }
    public bool AllowComments { get; set; } = true;
    public IReadOnlyList<string> Tags { get; set; } = Array.Empty<string>();
}

public class UpdatePoemRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public string Content { get; set; } = string.Empty;
    public ContentType ContentType { get; set; } = ContentType.Kavita;
    public string Language { get; set; } = "English";
    public int CategoryId { get; set; }
    public PoemVisibility Visibility { get; set; } = PoemVisibility.Public;
    public bool AllowComments { get; set; } = true;
    public IReadOnlyList<string> Tags { get; set; } = Array.Empty<string>();
}

public class UpdateVisibilityRequestDto
{
    public PoemVisibility Visibility { get; set; }
}

public class PoemSearchQueryDto : PaginationQuery
{
    public string? Search { get; set; }
    public string? Author { get; set; }
    public int? CategoryId { get; set; }
    public string? CategorySlug { get; set; }
    public ContentType? ContentType { get; set; }
    public string? Language { get; set; }
    public string? Tag { get; set; }
    public string SortBy { get; set; } = "newest";
}

public class WriterPoemsQueryDto : PaginationQuery
{
    public string? Search { get; set; }
    public PublicationStatus? Status { get; set; }
    public PoemVisibility? Visibility { get; set; }
    public ContentType? ContentType { get; set; }
}

public class PopularWriterDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public int PublicPoemCount { get; set; }
    public int FollowersCount { get; set; }
    public long TotalViews { get; set; }
}

public class HomeFeedDto
{
    public IReadOnlyList<PoemSummaryDto> FeaturedPoems { get; set; } = Array.Empty<PoemSummaryDto>();
    public IReadOnlyList<PoemSummaryDto> RecentPoems { get; set; } = Array.Empty<PoemSummaryDto>();
    public IReadOnlyList<PoemSummaryDto> TrendingPoems { get; set; } = Array.Empty<PoemSummaryDto>();
    public IReadOnlyList<PoemSummaryDto> LatestThoughts { get; set; } = Array.Empty<PoemSummaryDto>();
    public IReadOnlyList<PopularWriterDto> PopularWriters { get; set; } = Array.Empty<PopularWriterDto>();
    public IReadOnlyList<CategoryDto> Categories { get; set; } = Array.Empty<CategoryDto>();
}

public class WriterActivityItemDto
{
    public int Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class WriterDashboardDto
{
    public int TotalPoems { get; set; }
    public int PublishedPoems { get; set; }
    public int PrivatePoems { get; set; }
    public int DraftPoems { get; set; }
    public long TotalViews { get; set; }
    public int TotalLikes { get; set; }
    public int PendingAccessRequests { get; set; }
    public IReadOnlyList<PoemSummaryDto> RecentPoems { get; set; } = Array.Empty<PoemSummaryDto>();
    public IReadOnlyList<WriterActivityItemDto> RecentActivity { get; set; } = Array.Empty<WriterActivityItemDto>();
}

public class ContactMessageRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
