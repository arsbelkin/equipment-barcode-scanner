using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EquipmentScanner.Application.Configurations;
using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.Scan;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentScanner.Api.Controllers;

[ApiController]
[Route("api/scans")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ScansController : ControllerBase
{
    private readonly IScanService _scanService;

    public ScansController(IScanService scanService)
    {
        _scanService = scanService;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(PhotoStorageOptions.MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = PhotoStorageOptions.MaxRequestSize)]
    [ProducesResponseType<ScanInfoDTO>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<ScanInfoDTO>> Create(
        [FromForm] ScanCreateDTO dto, CancellationToken cancellationToken)
    {
        var scan = await _scanService.CreateScanAsync(GetUserId(), dto, cancellationToken);
        return CreatedAtAction(nameof(GetInfo), new { scanId = scan.Id }, scan);
    }

    [HttpGet]
    [ProducesResponseType<List<ScanInfoDTO>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<ScanInfoDTO>>> GetAll(CancellationToken cancellationToken)
    {
        var scans = await _scanService.GetScansAsync(GetUserId(), cancellationToken);
        return Ok(scans);
    }

    [HttpGet("{scanId:guid}")]
    [ProducesResponseType<ScanInfoDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ScanInfoDTO>> GetInfo(Guid scanId, CancellationToken cancellationToken)
    {
        var scan = await _scanService.GetScanInfoAsync(GetUserId(), scanId, cancellationToken);
        return Ok(scan);
    }

    [HttpGet("{scanId:guid}/photo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPhoto(Guid scanId, CancellationToken cancellationToken)
    {
        var photo = await _scanService.GetScanPhotoAsync(GetUserId(), scanId, cancellationToken);
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(photo.Content, photo.ContentType);
    }

    [HttpPatch("{scanId:guid}")]
    [Consumes("application/json")]
    [RequestSizeLimit(16 * 1024)]
    [ProducesResponseType<ScanInfoDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ScanInfoDTO>> Update(
        Guid scanId, ScanUpdateDTO dto, CancellationToken cancellationToken)
    {
        var scan = await _scanService.UpdateScanAsync(GetUserId(), scanId, dto, cancellationToken);
        return Ok(scan);
    }

    [HttpDelete("{scanId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid scanId, CancellationToken cancellationToken)
    {
        await _scanService.DeleteScanAsync(GetUserId(), scanId, cancellationToken);
        return NoContent();
    }

    private Guid GetUserId()
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(subject, out var userId))
            throw new NotValidUserException();

        return userId;
    }
}
