using FluentValidation;
using KavyaVerse.API.Extensions;
using KavyaVerse.API.Filters;
using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.AccessRequests;
using KavyaVerse.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace KavyaVerse.API.Controllers;

[ApiController]
[Route("api/access-requests")]
[Authorize]
public class AccessRequestsController : ControllerBase
{
    private readonly IAccessRequestService _accessRequestService;
    private readonly IValidator<CreateAccessRequestDto> _createValidator;
    private readonly IValidator<AccessDecisionDto> _decisionValidator;

    public AccessRequestsController(
        IAccessRequestService accessRequestService,
        IValidator<CreateAccessRequestDto> createValidator,
        IValidator<AccessDecisionDto> decisionValidator)
    {
        _accessRequestService = accessRequestService;
        _createValidator = createValidator;
        _decisionValidator = decisionValidator;
    }

    [HttpPost]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    public async Task<IActionResult> CreateRequest([FromBody] CreateAccessRequestDto request, CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await _accessRequestService.CreateRequestAsync(
            User.GetRequiredUserId(),
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<AccessRequestItemDto>.Ok(created, "Access request sent to the author."));
    }

    [HttpGet("received")]
    public async Task<IActionResult> GetReceived([FromQuery] AccessRequestQueryDto query, CancellationToken cancellationToken)
    {
        var result = await _accessRequestService.GetReceivedRequestsAsync(User.GetRequiredUserId(), query, cancellationToken);
        return Ok(ApiResponse<PagedResult<AccessRequestItemDto>>.Ok(result));
    }

    [HttpGet("sent")]
    public async Task<IActionResult> GetSent([FromQuery] AccessRequestQueryDto query, CancellationToken cancellationToken)
    {
        var result = await _accessRequestService.GetSentRequestsAsync(User.GetRequiredUserId(), query, cancellationToken);
        return Ok(ApiResponse<PagedResult<AccessRequestItemDto>>.Ok(result));
    }

    [HttpPut("{id:int}/approve")]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    public async Task<IActionResult> Approve(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AccessDecisionDto? decision, CancellationToken cancellationToken)
    {
        if (decision is not null)
        {
            await _decisionValidator.ValidateAndThrowAsync(decision, cancellationToken);
        }

        var updated = await _accessRequestService.ApproveRequestAsync(
            id,
            User.GetRequiredUserId(),
            decision,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<AccessRequestItemDto>.Ok(updated, "Access request approved."));
    }

    [HttpPut("{id:int}/reject")]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    public async Task<IActionResult> Reject(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AccessDecisionDto? decision, CancellationToken cancellationToken)
    {
        if (decision is not null)
        {
            await _decisionValidator.ValidateAndThrowAsync(decision, cancellationToken);
        }

        var updated = await _accessRequestService.RejectRequestAsync(
            id,
            User.GetRequiredUserId(),
            decision,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<AccessRequestItemDto>.Ok(updated, "Access request rejected."));
    }

    [HttpDelete("{id:int}/revoke")]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    public async Task<IActionResult> Revoke(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AccessDecisionDto? decision = null, CancellationToken cancellationToken = default)
    {
        if (decision is not null)
        {
            await _decisionValidator.ValidateAndThrowAsync(decision, cancellationToken);
        }

        var updated = await _accessRequestService.RevokeAccessAsync(
            id,
            User.GetRequiredUserId(),
            decision,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<AccessRequestItemDto>.Ok(updated, "Access revoked successfully."));
    }
}
