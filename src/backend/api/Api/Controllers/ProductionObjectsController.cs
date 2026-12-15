using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.ProductionObject;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentScanner.Api.Controllers;

[ApiController]
[Route("api/production-objects")]
[Authorize]
[RequestSizeLimit(64 * 1024)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public class ProductionObjectsController : ControllerBase
{
    private readonly IProductionObjectService _productionObjectService;

    public ProductionObjectsController(IProductionObjectService productionObjectService)
    {
        _productionObjectService = productionObjectService;
    }

    [HttpGet]
    [ProducesResponseType<List<ProductionObjectInfoDTO>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ProductionObjectInfoDTO>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await _productionObjectService.GetAllAsync(GetUserId(), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProductionObjectInfoDTO>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductionObjectInfoDTO>> GetInfo(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _productionObjectService.GetInfoAsync(GetUserId(), id, cancellationToken));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [Consumes("application/json")]
    [ProducesResponseType<ProductionObjectInfoDTO>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductionObjectInfoDTO>> Create(ProductionObjectSaveDTO dto, CancellationToken cancellationToken)
    {
        var productionObject = await _productionObjectService.CreateAsync(GetUserId(), dto, cancellationToken);
        return CreatedAtAction(nameof(GetInfo), new { productionObject.Id }, productionObject);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [Consumes("application/json")]
    [ProducesResponseType<ProductionObjectInfoDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductionObjectInfoDTO>> Update(Guid id, ProductionObjectSaveDTO dto, CancellationToken cancellationToken)
    {
        return Ok(await _productionObjectService.UpdateAsync(GetUserId(), id, dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _productionObjectService.DeleteAsync(GetUserId(), id, cancellationToken);
        return NoContent();
    }

    private Guid GetUserId()
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
            throw new NotValidUserException();
        return userId;
    }
}
