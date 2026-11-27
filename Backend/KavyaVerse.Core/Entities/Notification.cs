using KavyaVerse.Core.Enums;

namespace KavyaVerse.Core.Entities;

public class Notification
{
    public int Id { get; set; }
    public int RecipientUserId { get; set; }
    public ApplicationUser RecipientUser { get; set; } = null!;

    public int? ActorUserId { get; set; }
    public ApplicationUser? ActorUser { get; set; }

    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ReferenceType { get; set; }
    public int? ReferenceId { get; set; }
    public string? ActionUrl { get; set; }

    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
