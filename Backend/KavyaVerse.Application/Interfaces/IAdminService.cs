using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Admin;

namespace KavyaVerse.Application.Interfaces;

public interface IAdminService
{
    Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<AdminUserItemDto>> GetUsersAsync(AdminUsersQueryDto query, CancellationToken cancellationToken = default);
    Task<AdminUserItemDto> UpdateUserStatusAsync(int targetUserId, int adminUserId, UpdateUserStatusRequestDto request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminPoemItemDto>> GetPoemsAsync(AdminPoemsQueryDto query, CancellationToken cancellationToken = default);
    Task ToggleFeaturePoemAsync(int poemId, int adminUserId, bool isFeatured, CancellationToken cancellationToken = default);
    Task RemovePoemAsync(int poemId, int adminUserId, string? reason, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminCategoryItemDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<AdminCategoryItemDto> CreateCategoryAsync(UpsertCategoryRequestDto request, int adminUserId, CancellationToken cancellationToken = default);
    Task<AdminCategoryItemDto> UpdateCategoryAsync(int categoryId, UpsertCategoryRequestDto request, int adminUserId, CancellationToken cancellationToken = default);
    Task DeleteCategoryAsync(int categoryId, int adminUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminTagItemDto>> GetTagsAsync(CancellationToken cancellationToken = default);
    Task<AdminTagItemDto> CreateTagAsync(CreateTagRequestDto request, int adminUserId, CancellationToken cancellationToken = default);
    Task DeleteTagAsync(int tagId, int adminUserId, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminCommentItemDto>> GetCommentsAsync(PaginationQuery query, CancellationToken cancellationToken = default);
    Task DeleteCommentAsync(int commentId, int adminUserId, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminReportItemDto>> GetReportsAsync(AdminReportsQueryDto query, CancellationToken cancellationToken = default);
    Task<AdminReportItemDto> ResolveReportAsync(int reportId, int adminUserId, ResolveReportRequestDto request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminUploadAuditItemDto>> GetUploadsAuditAsync(PaginationQuery query, CancellationToken cancellationToken = default);
    Task RemoveUploadAsync(int fileId, int adminUserId, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminAccessRequestAuditItemDto>> GetAccessRequestsAuditAsync(PaginationQuery query, CancellationToken cancellationToken = default);
    Task<WebsiteSettingsDto> GetWebsiteSettingsAsync(CancellationToken cancellationToken = default);
    Task<WebsiteSettingsDto> UpdateWebsiteSettingsAsync(WebsiteSettingsDto request, int adminUserId, CancellationToken cancellationToken = default);
}
