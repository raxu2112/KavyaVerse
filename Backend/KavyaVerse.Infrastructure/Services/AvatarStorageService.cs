using KavyaVerse.Application.Interfaces;
using KavyaVerse.Infrastructure.Security;

namespace KavyaVerse.Infrastructure.Services;

public class AvatarStorageService : IAvatarStorageService
{
    private readonly IAppFileStorage _storage;

    public AvatarStorageService(IAppFileStorage storage)
    {
        _storage = storage;
    }

    public async Task<string> SaveAvatarAsync(FileUploadInput file, CancellationToken cancellationToken = default)
    {
        var extension = await FileSignatureValidator.ValidateAvatarImageAsync(
            file.Content,
            file.FileName,
            file.ContentType,
            file.Length,
            cancellationToken);

        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var mimeType = extension switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };
        await _storage.SaveAsync($"avatars/{storedFileName}", file.Content, mimeType, cancellationToken);

        return $"/api/users/avatars/{storedFileName}";
    }

    public async Task<(Stream Stream, string ContentType)?> OpenAvatarAsync(string fileName, CancellationToken cancellationToken = default)
    {
        // Guard against directory traversal by requiring an exact leaf filename.
        var safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName) || !string.Equals(safeName, fileName, StringComparison.Ordinal))
        {
            return null;
        }

        var extension = Path.GetExtension(safeName).ToLowerInvariant();
        var contentType = extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null
        };

        if (contentType is null)
        {
            return null;
        }

        var stream = await _storage.OpenReadAsync($"avatars/{safeName}", cancellationToken);
        return stream is null ? null : (stream, contentType);
    }

    public Task DeleteAvatarIfExistsAsync(string? avatarApiPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(avatarApiPath))
        {
            return Task.CompletedTask;
        }

        const string prefix = "/api/users/avatars/";
        if (!avatarApiPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        var fileName = Path.GetFileName(avatarApiPath);
        return _storage.DeleteIfExistsAsync($"avatars/{fileName}", cancellationToken);
    }
}
