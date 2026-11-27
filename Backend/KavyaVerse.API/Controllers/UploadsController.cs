using KavyaVerse.API.Extensions;
using KavyaVerse.API.Filters;
using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Uploads;
using KavyaVerse.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KavyaVerse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UploadsController : ControllerBase
{
    private readonly IFileUploadService _fileUploadService;

    public UploadsController(IFileUploadService fileUploadService)
    {
        _fileUploadService = fileUploadService;
    }

    public class UploadDocumentFormModel
    {
        public IFormFile File { get; set; } = null!;
        public int? PoemId { get; set; }
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(55 * 1024 * 1024)]
    public async Task<IActionResult> Upload([FromForm] UploadDocumentFormModel form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
        {
            return BadRequest(ApiResponse<object>.Fail("Please select a file to upload."));
        }

        await using var stream = form.File.OpenReadStream();
        var input = new FileUploadInput(stream, form.File.FileName, form.File.ContentType, form.File.Length);
        var uploaded = await _fileUploadService.UploadDocumentAsync(
            User.GetRequiredUserId(),
            input,
            form.PoemId,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return CreatedAtAction(nameof(GetMetadata), new { id = uploaded.Id },
            ApiResponse<UploadedFileDto>.Ok(uploaded, "File uploaded securely."));
    }

    [Authorize]
    [HttpGet("mine")]
    public async Task<IActionResult> GetMyUploads([FromQuery] PaginationQuery pagination, CancellationToken cancellationToken)
    {
        var result = await _fileUploadService.GetMyUploadsAsync(User.GetRequiredUserId(), pagination, cancellationToken);
        return Ok(ApiResponse<PagedResult<UploadedFileDto>>.Ok(result));
    }

    [AllowAnonymous]
    [HttpGet("{id:int}/metadata")]
    public async Task<IActionResult> GetMetadata(int id, [FromQuery] string? token, CancellationToken cancellationToken)
    {
        var dto = await _fileUploadService.GetMetadataAsync(id, User.TryGetUserId(), token, cancellationToken);
        return Ok(ApiResponse<UploadedFileDto>.Ok(dto));
    }

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    [HttpGet("{id:int}/download")]
    public async Task<IActionResult> Download(int id, [FromQuery] string? token, CancellationToken cancellationToken)
    {
        var (stream, contentType, fileName) = await _fileUploadService.OpenAuthorizedDownloadAsync(
            id, User.TryGetUserId(), token, cancellationToken);

        return File(stream, contentType, fileName);
    }

    [AllowAnonymous]
    [HttpGet("{id:int}/preview")]
    public async Task<IActionResult> Preview(int id, [FromQuery] string? token, CancellationToken cancellationToken)
    {
        var meta = await _fileUploadService.GetMetadataAsync(id, User.TryGetUserId(), token, cancellationToken);
        if (meta.PreviewType == "text")
        {
            var textPreview = await _fileUploadService.GetTextPreviewAsync(id, User.TryGetUserId(), token, cancellationToken);
            return Ok(ApiResponse<TextFilePreviewDto>.Ok(textPreview));
        }

        if (meta.PreviewType is "pdf" or "image")
        {
            var (stream, contentType, _) = await _fileUploadService.OpenAuthorizedDownloadAsync(
                id, User.TryGetUserId(), token, cancellationToken);

            // Serve inline without forcing attachment download so authorized PDFs/images render safely in modal viewers.
            return File(stream, contentType);
        }

        return BadRequest(ApiResponse<object>.Fail("Preview is not supported for this file format."));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpPatch("{id:int}/poem")]
    public async Task<IActionResult> AttachToPoem(int id, [FromBody] AttachFileToPoemRequestDto request, CancellationToken cancellationToken)
    {
        var updated = await _fileUploadService.AttachToPoemAsync(id, User.GetRequiredUserId(), request.PoemId, cancellationToken);
        return Ok(ApiResponse<UploadedFileDto>.Ok(updated, "File poem association updated."));
    }

    [Authorize]
    [ServiceFilter(typeof(RequireUnsuspendedUserFilter))]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _fileUploadService.DeleteUploadAsync(
            id,
            User.GetRequiredUserId(),
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);

        return Ok(ApiResponse<object?>.Ok(null, "File deleted successfully."));
    }
}
