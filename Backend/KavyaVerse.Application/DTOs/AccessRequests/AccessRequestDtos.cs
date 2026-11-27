using KavyaVerse.Application.Common;
using KavyaVerse.Core.Enums;

namespace KavyaVerse.Application.DTOs.AccessRequests;

public class CreateAccessRequestDto
{
    public int PoemId { get; set; }
    public string? Message { get; set; }
}

public class AccessDecisionDto
{
    public string? DecisionNote { get; set; }
}

public class AccessRequestItemDto
{
    public int Id { get; set; }
    public int PoemId { get; set; }
    public string PoemTitle { get; set; } = string.Empty;
    public string PoemSlug { get; set; } = string.Empty;
    public int AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorUsername { get; set; } = string.Empty;
    public int RequesterId { get; set; }
    public string RequesterName { get; set; } = string.Empty;
    public string RequesterUsername { get; set; } = string.Empty;
    public string? RequesterAvatarUrl { get; set; }
    public string? Message { get; set; }
    public AccessRequestStatus Status { get; set; }
    public string? DecisionNote { get; set; }
    public DateTime? RespondedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool HasActiveGrant { get; set; }
}

public class AccessRequestQueryDto : PaginationQuery
{
    public AccessRequestStatus? Status { get; set; }
}
