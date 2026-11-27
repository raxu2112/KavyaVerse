using KavyaVerse.Core.Enums;

namespace KavyaVerse.Core.Entities;

public class Poem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public string Content { get; set; } = string.Empty;
    public ContentType ContentType { get; set; } = ContentType.Kavita;
    public string Language { get; set; } = "English";
    public string? CoverImagePath { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int AuthorId { get; set; }
    public ApplicationUser Author { get; set; } = null!;

    public PoemVisibility Visibility { get; set; } = PoemVisibility.Public;
    public PublicationStatus PublicationStatus { get; set; } = PublicationStatus.Draft;

    // Required in direct links when Visibility == Unlisted to prevent sequential ID enumeration.
    public string? UnlistedToken { get; set; }

    public bool AllowComments { get; set; } = true;
    public bool IsFeatured { get; set; }
    public int ViewCount { get; set; }
    public int LikeCount { get; set; }
    public int CommentCount { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PoemTag> PoemTags { get; set; } = new List<PoemTag>();
    public ICollection<UploadedFile> UploadedFiles { get; set; } = new List<UploadedFile>();
    public ICollection<PoemAccessRequest> AccessRequests { get; set; } = new List<PoemAccessRequest>();
    public ICollection<PoemAccessGrant> AccessGrants { get; set; } = new List<PoemAccessGrant>();
    public ICollection<PoemView> PoemViews { get; set; } = new List<PoemView>();
    public ICollection<Like> Likes { get; set; } = new List<Like>();
    public ICollection<Bookmark> Bookmarks { get; set; } = new List<Bookmark>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Report> Reports { get; set; } = new List<Report>();
}
