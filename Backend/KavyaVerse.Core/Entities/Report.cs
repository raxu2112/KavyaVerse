using KavyaVerse.Core.Enums;

namespace KavyaVerse.Core.Entities;

public class Report
{
    public int Id { get; set; }
    public int ReporterId { get; set; }
    public ApplicationUser Reporter { get; set; } = null!;

    public ReportTargetType TargetType { get; set; }
    public int? TargetPoemId { get; set; }
    public Poem? TargetPoem { get; set; }

    public int? TargetCommentId { get; set; }
    public Comment? TargetComment { get; set; }

    public int? TargetUserId { get; set; }
    public ApplicationUser? TargetUser { get; set; }

    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
    public ReportStatus Status { get; set; } = ReportStatus.Pending;

    public int? ReviewedById { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }
    public string? ResolutionNote { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
