using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Uploads;
using KavyaVerse.Application.Interfaces;
using KavyaVerse.Core.Entities;
using KavyaVerse.Core.Enums;
using KavyaVerse.Core.Exceptions;
using KavyaVerse.Infrastructure.Persistence;
using KavyaVerse.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace KavyaVerse.Infrastructure.Services;

public class FileUploadService : IFileUploadService
{
    private const int MaxTextPreviewChars = 100_000;
    private static readonly string[] PreviewableExtensions = [".pdf", ".txt", ".docx", ".jpg", ".jpeg", ".png"];

    private readonly KavyaVerseDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;
    private readonly IAppFileStorage _storage;
    private readonly long _defaultMaxFileSizeBytes;

    public FileUploadService(
        KavyaVerseDbContext dbContext,
        IAuditLogService auditLogService,
        IAppFileStorage storage,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
        _storage = storage;

        var maxMb = configuration.GetValue<int?>("StorageSettings:MaxFileSizeMb") ?? 10;
        _defaultMaxFileSizeBytes = Math.Clamp(maxMb, 1, 50) * 1024L * 1024L;
    }

    public async Task<UploadedFileDto> UploadDocumentAsync(
        int uploaderId,
        FileUploadInput file,
        int? poemId,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var websiteMaxMb = await _dbContext.WebsiteSettings
            .AsNoTracking()
            .Select(w => (int?)w.MaxUploadSizeMb)
            .FirstOrDefaultAsync(cancellationToken);

        var effectiveMaxBytes = websiteMaxMb.HasValue
            ? Math.Clamp(websiteMaxMb.Value, 1, 50) * 1024L * 1024L
            : _defaultMaxFileSizeBytes;

        Poem? targetPoem = null;
        if (poemId.HasValue)
        {
            targetPoem = await _dbContext.Poems
                .FirstOrDefaultAsync(p => p.Id == poemId.Value && !p.IsDeleted, cancellationToken)
                ?? throw new NotFoundException("Target poem not found.");

            if (targetPoem.AuthorId != uploaderId)
            {
                throw new ForbiddenAccessException("You can only attach uploaded documents to your own poems.");
            }
        }

        var (extension, normalizedMime, fileKind) = await FileSignatureValidator.ValidateDocumentUploadAsync(
            file.Content,
            file.FileName,
            file.ContentType,
            file.Length,
            effectiveMaxBytes,
            cancellationToken);

        var now = DateTime.UtcNow;
        var relativeSubDir = $"{now:yyyy}/{now:MM}";
        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var relativePath = $"{relativeSubDir}/{storedFileName}";

        await _storage.SaveAsync($"documents/{relativePath}", file.Content, normalizedMime, cancellationToken);

        var cleanOriginalName = SanitizeOriginalFileName(file.FileName, extension);
        var entity = new UploadedFile
        {
            OriginalFileName = cleanOriginalName,
            StoredFileName = storedFileName,
            RelativeStoragePath = relativePath,
            ContentType = normalizedMime,
            FileExtension = extension,
            FileSizeBytes = file.Length,
            FileKind = fileKind,
            UploaderId = uploaderId,
            PoemId = targetPoem?.Id,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.UploadedFiles.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            uploaderId,
            "FileUploaded",
            "UploadedFile",
            entity.Id,
            $"Uploaded '{cleanOriginalName}' ({file.Length} bytes).",
            ipAddress,
            userAgent,
            cancellationToken);

        return MapDto(entity, targetPoem?.Title, targetPoem?.Slug);
    }

    public async Task<PagedResult<UploadedFileDto>> GetMyUploadsAsync(
        int uploaderId,
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.UploadedFiles
            .AsNoTracking()
            .Where(f => f.UploaderId == uploaderId && !f.IsDeleted)
            .OrderByDescending(f => f.CreatedAt);

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var items = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(f => new
            {
                File = f,
                PoemTitle = f.Poem != null && !f.Poem.IsDeleted ? f.Poem.Title : null,
                PoemSlug = f.Poem != null && !f.Poem.IsDeleted ? f.Poem.Slug : null
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<UploadedFileDto>
        {
            Items = items.Select(x => MapDto(x.File, x.PoemTitle, x.PoemSlug)).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<UploadedFileDto> GetMetadataAsync(
        int fileId,
        int? currentUserId,
        string? unlistedToken,
        CancellationToken cancellationToken = default)
    {
        var file = await LoadAndAuthorizeFileAsync(fileId, currentUserId, unlistedToken, cancellationToken);
        return MapDto(file, file.Poem?.Title, file.Poem?.Slug);
    }

    public async Task<(Stream Stream, string ContentType, string DownloadFileName)> OpenAuthorizedDownloadAsync(
        int fileId,
        int? currentUserId,
        string? unlistedToken,
        CancellationToken cancellationToken = default)
    {
        var file = await LoadAndAuthorizeFileAsync(fileId, currentUserId, unlistedToken, cancellationToken);
        var stream = await _storage.OpenReadAsync(BuildDocumentStorageKey(file.RelativeStoragePath), cancellationToken)
            ?? throw new NotFoundException("File content is no longer available on storage.");

        return (stream, file.ContentType, file.OriginalFileName);
    }

    public async Task<TextFilePreviewDto> GetTextPreviewAsync(
        int fileId,
        int? currentUserId,
        string? unlistedToken,
        CancellationToken cancellationToken = default)
    {
        var file = await LoadAndAuthorizeFileAsync(fileId, currentUserId, unlistedToken, cancellationToken);
        await using var stream = await _storage.OpenReadAsync(BuildDocumentStorageKey(file.RelativeStoragePath), cancellationToken)
            ?? throw new NotFoundException("File content is no longer available on storage.");

        string extracted;
        switch (file.FileExtension.ToLowerInvariant())
        {
            case ".txt":
                using (var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
                {
                    extracted = await reader.ReadToEndAsync(cancellationToken);
                }
                break;
            case ".docx":
                await using (var seekable = new MemoryStream())
                {
                    await stream.CopyToAsync(seekable, cancellationToken);
                    seekable.Position = 0;
                    extracted = ExtractDocxText(seekable);
                }
                break;
            default:
                throw new BadRequestException("Text preview is only supported for TXT and DOCX documents.");
        }

        var truncated = extracted.Length > MaxTextPreviewChars;
        if (truncated)
        {
            extracted = extracted[..MaxTextPreviewChars];
        }

        return new TextFilePreviewDto
        {
            FileId = file.Id,
            OriginalFileName = file.OriginalFileName,
            FileExtension = file.FileExtension,
            ExtractedText = extracted,
            Truncated = truncated
        };
    }

    public async Task<UploadedFileDto> AttachToPoemAsync(
        int fileId,
        int uploaderId,
        int? poemId,
        CancellationToken cancellationToken = default)
    {
        var file = await _dbContext.UploadedFiles
            .FirstOrDefaultAsync(f => f.Id == fileId && !f.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Uploaded file not found.");

        if (file.UploaderId != uploaderId)
        {
            throw new ForbiddenAccessException("You do not have permission to modify another writer's upload.");
        }

        Poem? poem = null;
        if (poemId.HasValue)
        {
            poem = await _dbContext.Poems
                .FirstOrDefaultAsync(p => p.Id == poemId.Value && !p.IsDeleted, cancellationToken)
                ?? throw new NotFoundException("Target poem not found.");

            if (poem.AuthorId != uploaderId)
            {
                throw new ForbiddenAccessException("You can only associate files with your own poems.");
            }
        }

        file.PoemId = poem?.Id;
        file.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapDto(file, poem?.Title, poem?.Slug);
    }

    public async Task DeleteUploadAsync(
        int fileId,
        int uploaderId,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var file = await _dbContext.UploadedFiles
            .FirstOrDefaultAsync(f => f.Id == fileId && !f.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Uploaded file not found.");

        if (file.UploaderId != uploaderId)
        {
            throw new ForbiddenAccessException("You do not have permission to delete another writer's file.");
        }

        file.IsDeleted = true;
        file.DeletedAt = DateTime.UtcNow;
        file.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _storage.DeleteIfExistsAsync(BuildDocumentStorageKey(file.RelativeStoragePath), cancellationToken);

        await _auditLogService.LogAsync(
            uploaderId,
            "FileDeleted",
            "UploadedFile",
            file.Id,
            $"Deleted uploaded file '{file.OriginalFileName}'.",
            ipAddress,
            userAgent,
            cancellationToken);
    }

    private async Task<UploadedFile> LoadAndAuthorizeFileAsync(
        int fileId,
        int? currentUserId,
        string? unlistedToken,
        CancellationToken cancellationToken)
    {
        var file = await _dbContext.UploadedFiles
            .AsNoTracking()
            .Include(f => f.Poem)
                .ThenInclude(p => p!.Author)
            .FirstOrDefaultAsync(f => f.Id == fileId && !f.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Uploaded file not found.");

        var isUploader = currentUserId.HasValue && file.UploaderId == currentUserId.Value;

        if (file.Poem is null || file.Poem.IsDeleted)
        {
            if (!isUploader)
            {
                throw new ForbiddenAccessException("You do not have permission to access this private upload.");
            }
            return file;
        }

        var poem = file.Poem;
        var isAuthor = currentUserId.HasValue && poem.AuthorId == currentUserId.Value;
        if (isAuthor)
        {
            return file;
        }

        if (poem.PublicationStatus != PublicationStatus.Published || !poem.Author.IsActive || poem.Author.IsSuspended)
        {
            throw new NotFoundException("Uploaded file not found.");
        }

        if (poem.Visibility == PoemVisibility.Private)
        {
            var hasGrant = currentUserId.HasValue && await _dbContext.PoemAccessGrants
                .AsNoTracking()
                .AnyAsync(g => g.PoemId == poem.Id && g.GrantedToUserId == currentUserId.Value && g.IsActive, cancellationToken);

            if (!hasGrant)
            {
                throw new ForbiddenAccessException("This file belongs to a private poem. Request access from the author to download it.");
            }
        }
        else if (poem.Visibility == PoemVisibility.Unlisted)
        {
            var hasGrant = currentUserId.HasValue && await _dbContext.PoemAccessGrants
                .AsNoTracking()
                .AnyAsync(g => g.PoemId == poem.Id && g.GrantedToUserId == currentUserId.Value && g.IsActive, cancellationToken);

            var validToken = !string.IsNullOrWhiteSpace(unlistedToken) &&
                             !string.IsNullOrWhiteSpace(poem.UnlistedToken) &&
                             CryptographicOperations.FixedTimeEquals(
                                 Encoding.UTF8.GetBytes(poem.UnlistedToken),
                                 Encoding.UTF8.GetBytes(unlistedToken.Trim()));

            if (!hasGrant && !validToken)
            {
                throw new ForbiddenAccessException("A valid direct share link is required to access this unlisted file.");
            }
        }

        return file;
    }

    private static string BuildDocumentStorageKey(string relativeStoragePath)
    {
        var normalized = (relativeStoragePath ?? string.Empty).Replace('\\', '/').TrimStart('/');
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Contains("..", StringComparison.Ordinal))
        {
            throw new ForbiddenAccessException("Invalid storage path reference.");
        }
        return $"documents/{normalized}";
    }

    private static string ExtractDocxText(Stream stream)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var documentEntry = archive.GetEntry("word/document.xml")
            ?? throw new BadRequestException("Invalid DOCX structure.");

        using var xmlStream = documentEntry.Open();
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };
        using var reader = XmlReader.Create(xmlStream, settings);
        var xDoc = XDocument.Load(reader);
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        var paragraphs = xDoc.Descendants(w + "p")
            .Select(p => string.Concat(p.Descendants(w + "t").Select(t => t.Value)));

        return string.Join(Environment.NewLine, paragraphs);
    }

    private static string SanitizeOriginalFileName(string fileName, string expectedExtension)
    {
        var leaf = Path.GetFileName(fileName ?? $"document{expectedExtension}");
        var baseName = Path.GetFileNameWithoutExtension(leaf);
        var invalidChars = Path.GetInvalidFileNameChars();
        var cleaned = new string(baseName.Where(c => !invalidChars.Contains(c) && !char.IsControl(c)).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            cleaned = "document";
        }
        if (cleaned.Length > 180)
        {
            cleaned = cleaned[..180];
        }
        return $"{cleaned}{expectedExtension}";
    }

    public static UploadedFileDto MapDto(UploadedFile f, string? poemTitle, string? poemSlug)
    {
        var ext = f.FileExtension.ToLowerInvariant();
        var previewType = ext switch
        {
            ".txt" or ".docx" => "text",
            ".pdf" => "pdf",
            ".jpg" or ".jpeg" or ".png" => "image",
            _ => "none"
        };

        return new UploadedFileDto
        {
            Id = f.Id,
            OriginalFileName = f.OriginalFileName,
            ContentType = f.ContentType,
            FileExtension = f.FileExtension,
            FileSizeBytes = f.FileSizeBytes,
            FileKind = f.FileKind,
            PoemId = f.PoemId,
            PoemTitle = poemTitle,
            PoemSlug = poemSlug,
            SupportsPreview = PreviewableExtensions.Contains(ext),
            PreviewType = previewType,
            CreatedAt = f.CreatedAt
        };
    }
}
