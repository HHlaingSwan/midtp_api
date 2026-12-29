using Idtp.Controller.Extensions;
using Idtp.Controller.Models;
using Idtp.Controller.Options;
using Idtp.Service.Common.Interfaces;
using Idtp.Service.Dtos.Catalog;
using Idtp.Service.Interfaces.Services;
using Idtp.Service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Idtp.Controller.Controllers;

[ApiController]
[Route("api/v1/media")]
public sealed class MediaController(
    IMediaService mediaService,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("upload")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.MediaUpload)]
    [RequestSizeLimit(MediaService.MaxUploadSizeBytes + 1024 * 1024)]
    [ProducesResponseType(typeof(MediaFileDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Upload(
        IFormFile file,
        [FromForm(Name = "organization_id")] Guid? organizationId,
        [FromForm] string category = "Gallery",
        [FromForm(Name = "alt_text_en")] string? altTextEn = null,
        [FromForm(Name = "alt_text_my")] string? altTextMy = null,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(ApiResponse.Fail("Please choose a non-empty file to upload."));
        }

        await using var stream = file.OpenReadStream();
        var result = await mediaService.UploadAsync(
            currentUser,
            organizationId,
            category,
            stream,
            file.FileName,
            file.ContentType,
            file.Length,
            altTextEn,
            altTextMy,
            cancellationToken);

        return result.ToCreatedResult(this, created => $"/api/v1/media/{created.Id}", "Media file uploaded successfully.");
    }

    [HttpPost("links")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.MediaUpload)]
    [ProducesResponseType(typeof(MediaFileDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateLink(
        [FromBody] CreateMediaLinkRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediaService.CreateExternalLinkAsync(currentUser, request, cancellationToken);
        return result.ToCreatedResult(this, created => $"/api/v1/media/{created.Id}", "External media link added successfully.");
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MediaFileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMetadata(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediaService.GetMetadataAsync(id, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("{id:guid}/content")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetContent(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediaService.OpenContentAsync(id, cancellationToken);
        if (result.IsFailure)
        {
            return result.ToActionResult(this);
        }

        var content = result.Value!;
        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return File(content.Stream, content.ContentType, enableRangeProcessing: true);
    }

    [HttpGet("organizations/{organizationId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<MediaFileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListOrganizationMedia(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var result = await mediaService.ListOrganizationMediaAsync(currentUser.UserId, organizationId, cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediaService.DeleteAsync(currentUser, id, cancellationToken);
        return result.ToActionResult(this, "Media item deleted successfully.");
    }
}
