using KavyaVerse.Core.Enums;

namespace KavyaVerse.Application.DTOs.Uploads;

public class UploadedFileDto
{
    public int Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string FileExtension { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public UploadedFileKind FileKind { get; set; }
    public int? PoemId { get; set; }
    public string? PoemTitle { get; set; }
    public string? PoemSlug { get; set; }
    public bool SupportsPreview { get; set; }
    public string PreviewType { get; set; } = "none";
    public DateTime CreatedAt { get; set; }
}

public class AttachFileToPoemRequestDto
{
    public int? PoemId { get; set; }
}

public class TextFilePreviewDto
{
    public int FileId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string FileExtension { get; set; } = string.Empty;
    public string ExtractedText { get; set; } = string.Empty;
    public bool Truncated { get; set; }
}
