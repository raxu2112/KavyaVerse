using KavyaVerse.Core.Enums;

namespace KavyaVerse.Core.Entities;

public class PoemAccessRequest
{
    public int Id { get; set; }
    public int PoemId { get; set; }
    public Poem Poem { get; set; } = null!;

    public int RequesterId { get; set; }
    public ApplicationUser Requester { get; set; } = null!;

    public string? Message { get; set; }
    public AccessRequestStatus Status { get; set; } = AccessRequestStatus.Pending;

    public int? RespondedById { get; set; }
    public ApplicationUser? RespondedBy { get; set; }
    public DateTime? RespondedAt { get; set; }
    public string? DecisionNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public PoemAccessGrant? AccessGrant { get; set; }
}
