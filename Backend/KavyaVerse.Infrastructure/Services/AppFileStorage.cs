using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace KavyaVerse.Infrastructure.Services;

/// <summary>
/// Unified binary object storage supporting Vercel Blob in cloud deployments
/// and local filesystem storage in local development/test runs.
/// </summary>
public interface IAppFileStorage
{
    Task SaveAsync(string relativeKey, Stream content, string contentType, CancellationToken cancellationToken = default);
    Task<Stream?> OpenReadAsync(string relativeKey, CancellationToken cancellationToken = default);
    Task DeleteIfExistsAsync(string relativeKey, CancellationToken cancellationToken = default);
}

public class HybridBlobFileStorage : IAppFileStorage
{
    private const string BlobApiBaseUrl = "https://vercel.com/api/blob";
    private const string BlobApiVersion = "13";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string? _blobToken;
    private readonly string? _storeId;
    private readonly string _localRoot;

    public HybridBlobFileStorage(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        _httpClientFactory = httpClientFactory;

        var rawToken = configuration["BLOB_READ_WRITE_TOKEN"]
            ?? Environment.GetEnvironmentVariable("BLOB_READ_WRITE_TOKEN");

        if (!string.IsNullOrWhiteSpace(rawToken))
        {
            _blobToken = rawToken.Trim();
            _storeId = ParseStoreId(_blobToken);
        }

        var configuredRoot = (configuration["StorageSettings:UploadRootPath"] ?? Path.Combine("..", "..", "Storage", "Uploads"))
            .Replace('\\', Path.DirectorySeparatorChar)
            .Replace('/', Path.DirectorySeparatorChar);
        _localRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, configuredRoot));
    }

    private bool UseVercelBlob => !string.IsNullOrWhiteSpace(_blobToken) && !string.IsNullOrWhiteSpace(_storeId);

    public async Task SaveAsync(string relativeKey, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        var key = NormalizeKey(relativeKey);

        if (UseVercelBlob)
        {
            await SaveToVercelBlobAsync(key, content, contentType, cancellationToken);
            return;
        }

        var fullPath = ResolveSafeLocalPath(key);
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        await using var output = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        if (content.CanSeek)
        {
            content.Position = 0;
        }
        await content.CopyToAsync(output, cancellationToken);
    }

    public async Task<Stream?> OpenReadAsync(string relativeKey, CancellationToken cancellationToken = default)
    {
        var key = NormalizeKey(relativeKey);

        if (UseVercelBlob)
        {
            return await OpenFromVercelBlobAsync(key, cancellationToken);
        }

        var fullPath = ResolveSafeLocalPath(key);
        if (!File.Exists(fullPath))
        {
            return null;
        }

        return new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public async Task DeleteIfExistsAsync(string relativeKey, CancellationToken cancellationToken = default)
    {
        var key = NormalizeKey(relativeKey);

        if (UseVercelBlob)
        {
            await DeleteFromVercelBlobAsync(key, cancellationToken);
            return;
        }

        var fullPath = ResolveSafeLocalPath(key);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private async Task SaveToVercelBlobAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        if (content.CanSeek)
        {
            content.Position = 0;
        }

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();

        using var request = new HttpRequestMessage(
            HttpMethod.Put,
            $"{BlobApiBaseUrl}/?pathname={Uri.EscapeDataString(key)}");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _blobToken);
        request.Headers.Add("x-api-version", BlobApiVersion);
        request.Headers.Add("x-vercel-blob-store-id", _storeId!);
        request.Headers.Add("x-vercel-blob-access", "private");
        request.Headers.Add("x-add-random-suffix", "0");
        request.Headers.Add("x-allow-overwrite", "1");
        request.Headers.Add("x-content-type", string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        request.Headers.Add("x-content-length", bytes.Length.ToString());

        var payload = new ByteArrayContent(bytes);
        payload.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        request.Content = payload;

        var client = _httpClientFactory.CreateClient("VercelBlob");
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Vercel Blob upload failed ({(int)response.StatusCode}): {body}");
        }
    }

    private async Task<Stream?> OpenFromVercelBlobAsync(string key, CancellationToken cancellationToken)
    {
        var blobUrl = BuildPrivateBlobUrl(key);
        using var request = new HttpRequestMessage(HttpMethod.Get, blobUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _blobToken);

        var client = _httpClientFactory.CreateClient("VercelBlob");
        var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            response.Dispose();
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(cancellationToken);
            response.Dispose();
            throw new InvalidOperationException($"Vercel Blob read failed ({(int)response.StatusCode}): {err}");
        }

        var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return new ResponseBoundStream(responseStream, response);
    }

    private async Task DeleteFromVercelBlobAsync(string key, CancellationToken cancellationToken)
    {
        var blobUrl = BuildPrivateBlobUrl(key);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{BlobApiBaseUrl}/delete");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _blobToken);
        request.Headers.Add("x-api-version", BlobApiVersion);
        request.Headers.Add("x-vercel-blob-store-id", _storeId!);
        request.Content = new StringContent(
            JsonSerializer.Serialize(new { urls = new[] { blobUrl } }),
            Encoding.UTF8,
            "application/json");

        var client = _httpClientFactory.CreateClient("VercelBlob");
        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.NotFound)
        {
            var err = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Vercel Blob delete failed ({(int)response.StatusCode}): {err}");
        }
    }

    private string BuildPrivateBlobUrl(string key)
    {
        var escapedPath = string.Join('/', key.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.EscapeDataString));
        return $"https://{_storeId}.private.blob.vercel-storage.com/{escapedPath}";
    }

    private static string? ParseStoreId(string token)
    {
        // Format: vercel_blob_rw_<storeId>_<secret>
        var parts = token.Split('_', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
        {
            return null;
        }

        var rawId = parts[3];
        return rawId.StartsWith("store_", StringComparison.OrdinalIgnoreCase)
            ? rawId["store_".Length..]
            : rawId;
    }

    private static string NormalizeKey(string relativeKey)
    {
        var normalized = (relativeKey ?? string.Empty).Replace('\\', '/').TrimStart('/');
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Contains("..", StringComparison.Ordinal))
        {
            throw new ArgumentException("Invalid storage key.", nameof(relativeKey));
        }

        return normalized;
    }

    private string ResolveSafeLocalPath(string normalizedKey)
    {
        var systemRelative = normalizedKey.Replace('/', Path.DirectorySeparatorChar);
        var combined = Path.GetFullPath(Path.Combine(_localRoot, systemRelative));
        if (!combined.StartsWith(_localRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Invalid local storage path reference.");
        }

        return combined;
    }

    private sealed class ResponseBoundStream : Stream
    {
        private readonly Stream _inner;
        private readonly HttpResponseMessage _response;

        public ResponseBoundStream(Stream inner, HttpResponseMessage response)
        {
            _inner = inner;
            _response = response;
        }

        public override bool CanRead => _inner.CanRead;
        public override bool CanSeek => _inner.CanSeek;
        public override bool CanWrite => _inner.CanWrite;
        public override long Length => _inner.Length;
        public override long Position
        {
            get => _inner.Position;
            set => _inner.Position = value;
        }

        public override void Flush() => _inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);
        public override void SetLength(long value) => _inner.SetLength(value);
        public override void Write(byte[] buffer, int offset, int count) => _inner.Write(buffer, offset, count);

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            _inner.ReadAsync(buffer, offset, count, cancellationToken);

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            _inner.ReadAsync(buffer, cancellationToken);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
                _response.Dispose();
            }
            base.Dispose(disposing);
        }

        public override async ValueTask DisposeAsync()
        {
            await _inner.DisposeAsync();
            _response.Dispose();
            await base.DisposeAsync();
        }
    }
}
