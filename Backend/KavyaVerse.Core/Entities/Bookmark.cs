namespace KavyaVerse.Core.Entities;

public class Bookmark
{
    public int Id { get; set; }
    public int PoemId { get; set; }
    public Poem Poem { get; set; } = null!;

    public int UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
