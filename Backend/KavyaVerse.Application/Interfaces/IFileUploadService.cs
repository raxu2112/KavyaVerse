using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Uploads;

namespace KavyaVerse.Application.Interfaces;

public interface IFileUploadService
{
    Task<UploadedFileDto> UploadDocumentAsync(
        int uploaderId,
        FileUploadInput file,
        int? poemId,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    Task<PagedResult<UploadedFileDto>> GetMyUploadsAsync(
        int uploaderId,
        PaginationQuery query,
        CancellationToken cancellationToken = default);

    Task<UploadedFileDto> GetMetadataAsync(
        int fileId,
        int? currentUserId,
        string? unlistedToken,
        CancellationToken cancellationToken = default);

    Task<(Stream Stream, string ContentType, string DownloadFileName)> OpenAuthorizedDownloadAsync(
        int fileId,
        int? currentUserId,
        string? unlistedToken,
        CancellationToken cancellationToken = default);

    Task<TextFilePreviewDto> GetTextPreviewAsync(
        int fileId,
        int? currentUserId,
        string? unlistedToken,
        CancellationToken cancellationToken = default);

    Task<UploadedFileDto> AttachToPoemAsync(
        int fileId,
        int uploaderId,
        int? poemId,
        CancellationToken cancellationToken = default);

    Task DeleteUploadAsync(
        int fileId,
        int uploaderId,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);
}
