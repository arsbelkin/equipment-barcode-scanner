using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.Equipment;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentScanner.Api.Controllers;

[ApiController]
[Route("api/equipment")]
[Authorize]
[RequestSizeLimit(64 * 1024)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public class EquipmentController : ControllerBase
{
    private readonly IEquipmentService _equipmentService;

    public EquipmentController(IEquipmentService equipmentService)
    {
        _equipmentService = equipmentService;
    }

    [HttpGet]
    [ProducesResponseType<List<EquipmentInfoDTO>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<EquipmentInfoDTO>>> GetAll(
        [FromQuery] EquipmentFilterDTO filter, CancellationToken cancellationToken)
    {
        return Ok(await _equipmentService.GetAllAsync(GetUserId(), filter, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<EquipmentInfoDTO>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EquipmentInfoDTO>> GetInfo(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _equipmentService.GetInfoAsync(GetUserId(), id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [Consumes("application/json")]
    [ProducesResponseType<EquipmentInfoDTO>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EquipmentInfoDTO>> Create(EquipmentSaveDTO dto, CancellationToken cancellationToken)
    {
        var equipment = await _equipmentService.CreateAsync(GetUserId(), dto, cancellationToken);
        return CreatedAtAction(nameof(GetInfo), new { equipment.Id }, equipment);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [Consumes("application/json")]
    [ProducesResponseType<EquipmentInfoDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EquipmentInfoDTO>> Update(Guid id, EquipmentSaveDTO dto, CancellationToken cancellationToken)
    {
        return Ok(await _equipmentService.UpdateAsync(GetUserId(), id, dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _equipmentService.DeleteAsync(GetUserId(), id, cancellationToken);
        return NoContent();
    }

    private Guid GetUserId()
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
            throw new NotValidUserException();
        return userId;
    }
}
