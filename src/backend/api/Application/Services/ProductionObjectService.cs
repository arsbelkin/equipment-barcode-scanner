using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.ProductionObject;
using EquipmentScanner.Domain.Models;

namespace EquipmentScanner.Application.Services;

public class ProductionObjectService : IProductionObjectService
{
    private readonly IProductionObjectRepository _productionObjectRepository;
    private readonly CatalogAccessService _catalogAccessService;

    public ProductionObjectService(IProductionObjectRepository productionObjectRepository, CatalogAccessService catalogAccessService)
    {
        _productionObjectRepository = productionObjectRepository;
        _catalogAccessService = catalogAccessService;
    }

    public async Task<List<ProductionObjectInfoDTO>> GetAllAsync(Guid userId, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, false, cancellationToken);
        var objects = await _productionObjectRepository.GetAllAsync(cancellationToken);
        return objects.Select(CatalogDtoMapper.ToDto).ToList();
    }

    public async Task<ProductionObjectInfoDTO> GetInfoAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, false, cancellationToken);
        return CatalogDtoMapper.ToDto(await FindAsync(id, cancellationToken));
    }

    public async Task<ProductionObjectInfoDTO> CreateAsync(Guid userId, ProductionObjectSaveDTO dto, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, true, cancellationToken);
        var productionObject = await PrepareAsync(Guid.NewGuid(), dto, cancellationToken);
        await _productionObjectRepository.CreateAsync(productionObject, cancellationToken);
        return CatalogDtoMapper.ToDto(productionObject);
    }

    public async Task<ProductionObjectInfoDTO> UpdateAsync(Guid userId, Guid id, ProductionObjectSaveDTO dto, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, true, cancellationToken);
        await FindAsync(id, cancellationToken);
        var productionObject = await PrepareAsync(id, dto, cancellationToken);
        await _productionObjectRepository.UpdateAsync(productionObject, cancellationToken);
        return CatalogDtoMapper.ToDto(productionObject);
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, true, cancellationToken);
        await FindAsync(id, cancellationToken);
        if (await _productionObjectRepository.HasEquipmentAsync(id, cancellationToken))
            throw new CatalogConflictException("Нельзя удалить объект добычи, на котором установлено оборудование.");
        await _productionObjectRepository.DeleteAsync(id, cancellationToken);
    }

    private async Task<ProductionObject> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _productionObjectRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new CatalogNotFoundException("Объект добычи не найден.");
    }

    private async Task<ProductionObject> PrepareAsync(Guid id, ProductionObjectSaveDTO dto, CancellationToken cancellationToken)
    {
        var code = CatalogInput.Code(dto.Code, 50);
        if (await _productionObjectRepository.CodeExistsAsync(code, id, cancellationToken))
            throw new CatalogConflictException("Объект добычи с таким кодом уже существует.", "code");
        return new ProductionObject
        {
            Id = id,
            Code = code,
            Name = CatalogInput.RequiredText(dto.Name, "name"),
            Type = CatalogInput.RequiredText(dto.Type, "type"),
            Location = CatalogInput.RequiredText(dto.Location, "location"),
            Description = CatalogInput.OptionalText(dto.Description, "description")
        };
    }
}
