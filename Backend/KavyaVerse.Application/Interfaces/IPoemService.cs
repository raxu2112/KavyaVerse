using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Poems;

namespace KavyaVerse.Application.Interfaces;

public interface IPoemService
{
    Task<PagedResult<PoemSummaryDto>> GetPublicPoemsAsync(PoemSearchQueryDto query, CancellationToken cancellationToken = default);
    Task<HomeFeedDto> GetHomeFeedAsync(CancellationToken cancellationToken = default);
    Task<PoemDetailDto> GetPoemByIdAsync(int id, int? currentUserId, string? unlistedToken, string? viewerHash = null, CancellationToken cancellationToken = default);
    Task<PoemDetailDto> GetPoemBySlugAsync(string slug, int? currentUserId, string? unlistedToken, string? viewerHash = null, CancellationToken cancellationToken = default);
    Task<PagedResult<PoemSummaryDto>> GetWriterPublicPoemsAsync(string username, PaginationQuery query, string? filterType = null, CancellationToken cancellationToken = default);
    Task<PagedResult<PoemSummaryDto>> GetMyPoemsAsync(int authorId, WriterPoemsQueryDto query, CancellationToken cancellationToken = default);
    Task<WriterDashboardDto> GetWriterDashboardAsync(int authorId, CancellationToken cancellationToken = default);
    Task<PoemDetailDto> CreatePoemAsync(int authorId, CreatePoemRequestDto request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<PoemDetailDto> UpdatePoemAsync(int poemId, int authorId, UpdatePoemRequestDto request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<PoemDetailDto> UpdateVisibilityAsync(int poemId, int authorId, UpdateVisibilityRequestDto request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<PoemDetailDto> PublishPoemAsync(int poemId, int authorId, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<PoemDetailDto> UnpublishPoemAsync(int poemId, int authorId, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<PoemDetailDto> ArchivePoemAsync(int poemId, int authorId, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task DeletePoemAsync(int poemId, int authorId, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<PoemDetailDto> UpdateCoverImageAsync(int poemId, int authorId, FileUploadInput coverFile, CancellationToken cancellationToken = default);
    Task<(Stream Stream, string ContentType)?> OpenCoverImageAsync(string fileName, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TagDto>> GetPopularTagsAsync(int limit = 30, CancellationToken cancellationToken = default);
    Task<PagedResult<PopularWriterDto>> GetPublicWritersAsync(string? search, PaginationQuery query, CancellationToken cancellationToken = default);
    Task SubmitContactMessageAsync(ContactMessageRequestDto request, CancellationToken cancellationToken = default);
}
