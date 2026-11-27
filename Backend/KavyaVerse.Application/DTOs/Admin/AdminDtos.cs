using KavyaVerse.Application.Common;
using KavyaVerse.Core.Enums;

namespace KavyaVerse.Application.DTOs.Admin;

public class AdminActivityItemDto
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string? Username { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminDashboardDto
{
    public int TotalUsers { get; set; }
    public int TotalWriters { get; set; }
    public int TotalPoems { get; set; }
    public int PublishedPoems { get; set; }
    public int PrivatePoems { get; set; }
    public int PendingReports { get; set; }
    public int TotalComments { get; set; }
    public long TotalViews { get; set; }
    public IReadOnlyList<AdminActivityItemDto> RecentActivity { get; set; } = Array.Empty<AdminActivityItemDto>();
}

public class AdminUsersQueryDto : PaginationQuery
{
    public string? Search { get; set; }
    public bool WritersOnly { get; set; }
    public bool SuspendedOnly { get; set; }
}

public class AdminUserItemDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsSuspended { get; set; }
    public string? SuspensionReason { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
    public int PoemCount { get; set; }
    public int PublishedPoemCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class UpdateUserStatusRequestDto
{
    public bool IsActive { get; set; } = true;
    public bool IsSuspended { get; set; }
    public string? SuspensionReason { get; set; }
}

public class AdminPoemsQueryDto : PaginationQuery
{
    public string? Search { get; set; }
    public PoemVisibility? Visibility { get; set; }
    public PublicationStatus? Status { get; set; }
}

public class AdminPoemItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? PublicExcerpt { get; set; }
    public ContentType ContentType { get; set; }
    public string Language { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorUsername { get; set; } = string.Empty;
    public PoemVisibility Visibility { get; set; }
    public PublicationStatus PublicationStatus { get; set; }
    public bool IsFeatured { get; set; }
    public int ViewCount { get; set; }
    public int LikeCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ToggleFeaturePoemRequestDto
{
    public bool IsFeatured { get; set; }
}

public class RemovePoemRequestDto
{
    public string? Reason { get; set; }
}

public class UpsertCategoryRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? IconName { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class AdminCategoryItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? IconName { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public int PoemCount { get; set; }
}

public class AdminTagItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int PoemCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateTagRequestDto
{
    public string Name { get; set; } = string.Empty;
}

public class AdminCommentItemDto
{
    public int Id { get; set; }
    public int PoemId { get; set; }
    public string PoemTitle { get; set; } = string.Empty;
    public string PoemSlug { get; set; } = string.Empty;
    public int AuthorId { get; set; }
    public string CommentAuthorUsername { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class AdminReportsQueryDto : PaginationQuery
{
    public ReportStatus? Status { get; set; }
}

public class AdminReportItemDto
{
    public int Id { get; set; }
    public ReportTargetType TargetType { get; set; }
    public int? TargetPoemId { get; set; }
    public string? TargetPoemTitle { get; set; }
    public string? TargetPoemSlug { get; set; }
    public int? TargetCommentId { get; set; }
    public int? TargetUserId { get; set; }
    public string? TargetUsername { get; set; }
    public string ReporterUsername { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
    public ReportStatus Status { get; set; }
    public string? ResolutionNote { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ResolveReportRequestDto
{
    public ReportStatus Status { get; set; } = ReportStatus.Resolved;
    public string? ResolutionNote { get; set; }
}

public class AdminUploadAuditItemDto
{
    public int Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string FileExtension { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string UploaderUsername { get; set; } = string.Empty;
    public int? PoemId { get; set; }
    public string? PoemTitle { get; set; }
    public PoemVisibility? PoemVisibility { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminAccessRequestAuditItemDto
{
    public int Id { get; set; }
    public int PoemId { get; set; }
    public string PoemTitle { get; set; } = string.Empty;
    public string OwnerUsername { get; set; } = string.Empty;
    public string RequesterUsername { get; set; } = string.Empty;
    public AccessRequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
}

public class WebsiteSettingsDto
{
    public string SiteName { get; set; } = "KavyaVerse";
    public string Tagline { get; set; } = string.Empty;
    public bool AllowRegistrations { get; set; } = true;
    public bool RequireEmailVerification { get; set; }
    public int MaxUploadSizeMb { get; set; } = 10;
    public bool MaintenanceMode { get; set; }
    public string ContactEmail { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
