using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.AccessRequests;

namespace KavyaVerse.Application.Interfaces;

public interface IAccessRequestService
{
    Task<AccessRequestItemDto> CreateRequestAsync(
        int requesterId,
        CreateAccessRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AccessRequestItemDto>> GetReceivedRequestsAsync(
        int ownerId,
        AccessRequestQueryDto query,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AccessRequestItemDto>> GetSentRequestsAsync(
        int requesterId,
        AccessRequestQueryDto query,
        CancellationToken cancellationToken = default);

    Task<AccessRequestItemDto> ApproveRequestAsync(
        int requestId,
        int ownerId,
        AccessDecisionDto? decision,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    Task<AccessRequestItemDto> RejectRequestAsync(
        int requestId,
        int ownerId,
        AccessDecisionDto? decision,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    Task<AccessRequestItemDto> RevokeAccessAsync(
        int requestId,
        int ownerId,
        AccessDecisionDto? decision,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);
}
