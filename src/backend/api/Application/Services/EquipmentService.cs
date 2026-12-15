using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.Equipment;
using EquipmentScanner.Domain.Models;

namespace EquipmentScanner.Application.Services;

public class EquipmentService : IEquipmentService
{
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IEquipmentTypeRepository _equipmentTypeRepository;
    private readonly IProductionObjectRepository _productionObjectRepository;
    private readonly CatalogAccessService _catalogAccessService;

    public EquipmentService(IEquipmentRepository equipmentRepository, IEquipmentTypeRepository equipmentTypeRepository,
        IProductionObjectRepository productionObjectRepository, CatalogAccessService catalogAccessService)
    {
        _equipmentRepository = equipmentRepository;
        _equipmentTypeRepository = equipmentTypeRepository;
        _productionObjectRepository = productionObjectRepository;
        _catalogAccessService = catalogAccessService;
    }

    public async Task<List<EquipmentInfoDTO>> GetAllAsync(Guid userId, EquipmentFilterDTO filter, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, false, cancellationToken);
        if (filter.EquipmentTypeId == Guid.Empty || filter.ProductionObjectId == Guid.Empty)
            throw new InvalidCatalogDataException("Идентификатор фильтра не должен быть пустым.");
        var equipment = await _equipmentRepository.GetAllAsync(filter.EquipmentTypeId, filter.ProductionObjectId, cancellationToken);
        return equipment.Select(CatalogDtoMapper.ToDto).ToList();
    }

    public async Task<EquipmentInfoDTO> GetInfoAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, false, cancellationToken);
        return CatalogDtoMapper.ToDto(await FindAsync(id, cancellationToken));
    }

    public async Task<EquipmentInfoDTO> CreateAsync(Guid userId, EquipmentSaveDTO dto, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, true, cancellationToken);
        var equipment = await PrepareAsync(Guid.NewGuid(), dto, cancellationToken);
        await _equipmentRepository.CreateAsync(equipment, cancellationToken);
        return CatalogDtoMapper.ToDto(await FindAsync(equipment.Id, cancellationToken));
    }

    public async Task<EquipmentInfoDTO> UpdateAsync(Guid userId, Guid id, EquipmentSaveDTO dto, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, true, cancellationToken);
        await FindAsync(id, cancellationToken);
        var equipment = await PrepareAsync(id, dto, cancellationToken);
        await _equipmentRepository.UpdateAsync(equipment, cancellationToken);
        return CatalogDtoMapper.ToDto(await FindAsync(id, cancellationToken));
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, true, cancellationToken);
        await FindAsync(id, cancellationToken);
        await _equipmentRepository.DeleteAsync(id, cancellationToken);
    }

    private async Task<Equipment> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _equipmentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new CatalogNotFoundException("Оборудование не найдено.");
    }

    private async Task<Equipment> PrepareAsync(Guid id, EquipmentSaveDTO dto, CancellationToken cancellationToken)
    {
        var code = CatalogInput.Code(dto.Code, 50);
        if (await _equipmentRepository.CodeExistsAsync(code, id, cancellationToken))
            throw new CatalogConflictException("Оборудование с таким кодом уже существует.", "code");
        var equipmentType = await _equipmentTypeRepository.GetByIdAsync(dto.EquipmentTypeId, cancellationToken)
            ?? throw new InvalidCatalogDataException("Указанный тип оборудования не существует.", "equipmentTypeId");
        var productionObject = await _productionObjectRepository.GetByIdAsync(dto.ProductionObjectId, cancellationToken)
            ?? throw new InvalidCatalogDataException("Указанный объект добычи не существует.", "productionObjectId");
        if (!dto.Parameters.HasValue)
            throw new InvalidCatalogDataException("Укажите характеристики оборудования.", "parameters");
        EquipmentParametersValidator.Validate(dto.Parameters.Value, equipmentType.Code);

        return new Equipment
        {
            Id = id,
            Code = code,
            Name = CatalogInput.RequiredText(dto.Name, "name"),
            EquipmentTypeId = equipmentType.Id,
            ProductionObjectId = productionObject.Id,
            Manufacturer = CatalogInput.OptionalText(dto.Manufacturer, "manufacturer"),
            Model = CatalogInput.OptionalText(dto.Model, "model"),
            SerialNumber = CatalogInput.OptionalText(dto.SerialNumber, "serialNumber"),
            Location = CatalogInput.OptionalText(dto.Location, "location"),
            Description = CatalogInput.OptionalText(dto.Description, "description"),
            Parameters = dto.Parameters.Value.GetRawText()
        };
    }
}
