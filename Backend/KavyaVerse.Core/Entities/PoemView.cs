namespace KavyaVerse.Core.Entities;

public class PoemView
{
    public int Id { get; set; }

    public int PoemId { get; set; }
    public Poem Poem { get; set; } = null!;

    public int? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public string? ViewerHash { get; set; }

    public DateTime ViewedAtUtc { get; set; } = DateTime.UtcNow;
}
