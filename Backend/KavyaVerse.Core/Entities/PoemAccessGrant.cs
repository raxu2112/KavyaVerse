namespace KavyaVerse.Core.Entities;

public class PoemAccessGrant
{
    public int Id { get; set; }
    public int PoemId { get; set; }
    public Poem Poem { get; set; } = null!;

    public int GrantedToUserId { get; set; }
    public ApplicationUser GrantedToUser { get; set; } = null!;

    public int GrantedByUserId { get; set; }
    public ApplicationUser GrantedByUser { get; set; } = null!;

    public int? AccessRequestId { get; set; }
    public PoemAccessRequest? AccessRequest { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAt { get; set; }
    public int? RevokedById { get; set; }
    public ApplicationUser? RevokedBy { get; set; }
}
