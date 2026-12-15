using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.EquipmentType;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentScanner.Api.Controllers;

[ApiController]
[Route("api/equipment-types")]
[Authorize]
[RequestSizeLimit(64 * 1024)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public class EquipmentTypesController : ControllerBase
{
    private readonly IEquipmentTypeService _equipmentTypeService;

    public EquipmentTypesController(IEquipmentTypeService equipmentTypeService)
    {
        _equipmentTypeService = equipmentTypeService;
    }

    [HttpGet]
    [ProducesResponseType<List<EquipmentTypeInfoDTO>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<EquipmentTypeInfoDTO>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _equipmentTypeService.GetAllAsync(GetUserId(), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<EquipmentTypeInfoDTO>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EquipmentTypeInfoDTO>> GetInfo(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _equipmentTypeService.GetInfoAsync(GetUserId(), id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [Consumes("application/json")]
    [ProducesResponseType<EquipmentTypeInfoDTO>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EquipmentTypeInfoDTO>> Create(EquipmentTypeSaveDTO dto, CancellationToken cancellationToken)
    {
        var equipmentType = await _equipmentTypeService.CreateAsync(GetUserId(), dto, cancellationToken);
        return CreatedAtAction(nameof(GetInfo), new { equipmentType.Id }, equipmentType);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [Consumes("application/json")]
    [ProducesResponseType<EquipmentTypeInfoDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EquipmentTypeInfoDTO>> Update(Guid id, EquipmentTypeSaveDTO dto, CancellationToken cancellationToken)
    {
        return Ok(await _equipmentTypeService.UpdateAsync(GetUserId(), id, dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _equipmentTypeService.DeleteAsync(GetUserId(), id, cancellationToken);
        return NoContent();
    }

    private Guid GetUserId()
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
            throw new NotValidUserException();
        return userId;
    }
}
