namespace KavyaVerse.Core.Entities;

public class Follower
{
    public int Id { get; set; }
    public int FollowerId { get; set; }
    public ApplicationUser FollowerUser { get; set; } = null!;

    public int FollowingId { get; set; }
    public ApplicationUser FollowingUser { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
