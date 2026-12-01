using System.IO.Compression;
using System.Text;
using KavyaVerse.Core.Enums;
using KavyaVerse.Core.Exceptions;

namespace KavyaVerse.Infrastructure.Security;

public static class FileSignatureValidator
{
    private const long MaxAvatarSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly Dictionary<string, string[]> AvatarMimeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ["image/jpeg", "image/jpg", "image/pjpeg"],
        [".jpeg"] = ["image/jpeg", "image/jpg", "image/pjpeg"],
        [".png"] = ["image/png", "image/x-png"],
        [".webp"] = ["image/webp"]
    };

    private static readonly Dictionary<string, (string[] Mimes, UploadedFileKind Kind)> DocumentRules = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = (["application/pdf"], UploadedFileKind.Document),
        [".docx"] = (["application/vnd.openxmlformats-officedocument.wordprocessingml.document"], UploadedFileKind.Document),
        [".txt"] = (["text/plain"], UploadedFileKind.Document),
        [".jpg"] = (["image/jpeg"], UploadedFileKind.CoverImage),
        [".jpeg"] = (["image/jpeg"], UploadedFileKind.CoverImage),
        [".png"] = (["image/png"], UploadedFileKind.CoverImage)
    };

    public static async Task<string> ValidateAvatarImageAsync(
        Stream stream,
        string fileName,
        string contentType,
        long length,
        CancellationToken cancellationToken = default)
    {
        if (length <= 0 || length > MaxAvatarSizeBytes)
        {
            throw new BadRequestException("Image must be between 1 byte and 5 MB.");
        }

        var extension = Path.GetExtension(fileName)?.ToLowerInvariant() ?? string.Empty;
        var normalizedMime = (contentType ?? string.Empty).Split(';')[0].Trim();
        if (!AvatarMimeMap.TryGetValue(extension, out var allowedMimes) ||
            (!string.IsNullOrWhiteSpace(normalizedMime) &&
             !string.Equals(normalizedMime, "application/octet-stream", StringComparison.OrdinalIgnoreCase) &&
             !allowedMimes.Contains(normalizedMime, StringComparer.OrdinalIgnoreCase)))
        {
            throw new BadRequestException("Only JPG, PNG, and WebP images are allowed.");
        }

        if (!await HasValidImageSignatureAsync(stream, extension, cancellationToken))
        {
            throw new BadRequestException("Uploaded image failed server-side file signature verification.");
        }

        return extension;
    }

    public static async Task<(string Extension, string NormalizedContentType, UploadedFileKind FileKind)> ValidateDocumentUploadAsync(
        Stream stream,
        string fileName,
        string contentType,
        long length,
        long maxFileSizeBytes,
        CancellationToken cancellationToken = default)
    {
        if (length <= 0 || length > maxFileSizeBytes)
        {
            throw new BadRequestException($"File size must be between 1 byte and {maxFileSizeBytes / (1024 * 1024)} MB.");
        }

        var extension = Path.GetExtension(fileName)?.ToLowerInvariant() ?? string.Empty;
        if (!DocumentRules.TryGetValue(extension, out var rule))
        {
            throw new BadRequestException("Unsupported file type. Allowed types: PDF, DOCX, TXT, JPG, PNG.");
        }

        var normalizedMime = contentType.Split(';')[0].Trim();
        if (!rule.Mimes.Contains(normalizedMime, StringComparer.OrdinalIgnoreCase))
        {
            throw new BadRequestException($"Invalid MIME type '{normalizedMime}' for {extension} file.");
        }

        if (stream.CanSeek) stream.Position = 0;

        switch (extension)
        {
            case ".jpg":
            case ".jpeg":
            case ".png":
                if (!await HasValidImageSignatureAsync(stream, extension, cancellationToken))
                {
                    throw new BadRequestException("Image file failed magic-byte verification.");
                }
                break;

            case ".pdf":
                if (!await StartsWithAsync(stream, "%PDF-"u8.ToArray(), cancellationToken))
                {
                    throw new BadRequestException("PDF file failed magic-byte verification.");
                }
                break;

            case ".docx":
                if (!await ValidateDocxArchiveAsync(stream, cancellationToken))
                {
                    throw new BadRequestException("DOCX file failed archive signature verification.");
                }
                break;

            case ".txt":
                await ValidatePlainTextAsync(stream, cancellationToken);
                break;
        }

        if (stream.CanSeek) stream.Position = 0;
        return (extension, rule.Mimes[0], rule.Kind);
    }

    private static async Task<bool> HasValidImageSignatureAsync(Stream stream, string extension, CancellationToken cancellationToken)
    {
        if (stream.CanSeek) stream.Position = 0;
        var header = new byte[12];
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, 12), cancellationToken);
        if (stream.CanSeek) stream.Position = 0;

        return extension switch
        {
            ".jpg" or ".jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 8 &&
                      header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                      header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".webp" => bytesRead >= 12 &&
                       header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F' &&
                       header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P',
            _ => false
        };
    }

    private static async Task<bool> StartsWithAsync(Stream stream, byte[] signature, CancellationToken cancellationToken)
    {
        if (stream.CanSeek) stream.Position = 0;
        var buffer = new byte[signature.Length];
        var read = await stream.ReadAsync(buffer.AsMemory(0, signature.Length), cancellationToken);
        if (stream.CanSeek) stream.Position = 0;
        return read == signature.Length && buffer.SequenceEqual(signature);
    }

    private static async Task<bool> ValidateDocxArchiveAsync(Stream stream, CancellationToken cancellationToken)
    {
        if (!await StartsWithAsync(stream, [0x50, 0x4B, 0x03, 0x04], cancellationToken))
        {
            return false;
        }

        try
        {
            if (stream.CanSeek) stream.Position = 0;
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            var hasContentTypes = archive.Entries.Any(e => e.FullName.Equals("[Content_Types].xml", StringComparison.OrdinalIgnoreCase));
            var hasWordFolder = archive.Entries.Any(e => e.FullName.StartsWith("word/", StringComparison.OrdinalIgnoreCase));
            if (stream.CanSeek) stream.Position = 0;
            return hasContentTypes && hasWordFolder;
        }
        catch
        {
            return false;
        }
    }

    private static async Task ValidatePlainTextAsync(Stream stream, CancellationToken cancellationToken)
    {
        if (stream.CanSeek) stream.Position = 0;
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, cancellationToken);
        var bytes = ms.ToArray();
        if (stream.CanSeek) stream.Position = 0;

        // Reject binary/executable payloads masquerading as .txt.
        if (bytes.Length >= 2 && bytes[0] == 0x4D && bytes[1] == 0x5A) // MZ PE executable
        {
            throw new BadRequestException("Executable content is not allowed.");
        }
        if (bytes.Length >= 4 && bytes[0] == 0x7F && bytes[1] == 0x45 && bytes[2] == 0x4C && bytes[3] == 0x46) // ELF
        {
            throw new BadRequestException("Executable content is not allowed.");
        }
        if (bytes.Any(b => b == 0x00))
        {
            throw new BadRequestException("Binary data is not permitted in TXT uploads.");
        }

        try
        {
            var utf8Strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            utf8Strict.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            throw new BadRequestException("TXT upload must be valid UTF-8 encoded text.");
        }
    }
}
