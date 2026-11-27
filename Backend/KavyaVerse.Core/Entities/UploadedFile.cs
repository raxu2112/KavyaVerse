using KavyaVerse.Core.Enums;

namespace KavyaVerse.Core.Entities;

public class UploadedFile
{
    public int Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string RelativeStoragePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string FileExtension { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public UploadedFileKind FileKind { get; set; } = UploadedFileKind.Document;

    public int UploaderId { get; set; }
    public ApplicationUser Uploader { get; set; } = null!;

    public int? PoemId { get; set; }
    public Poem? Poem { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
