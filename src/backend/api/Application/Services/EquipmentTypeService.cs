using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.EquipmentType;
using EquipmentScanner.Domain.Models;

namespace EquipmentScanner.Application.Services;

public class EquipmentTypeService : IEquipmentTypeService
{
    private readonly IEquipmentTypeRepository _equipmentTypeRepository;
    private readonly CatalogAccessService _catalogAccessService;

    public EquipmentTypeService(IEquipmentTypeRepository equipmentTypeRepository, CatalogAccessService catalogAccessService)
    {
        _equipmentTypeRepository = equipmentTypeRepository;
        _catalogAccessService = catalogAccessService;
    }

    public async Task<List<EquipmentTypeInfoDTO>> GetAllAsync(Guid userId, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, false, cancellationToken);
        var types = await _equipmentTypeRepository.GetAllAsync(cancellationToken);
        return types.Select(CatalogDtoMapper.ToDto).ToList();
    }

    public async Task<EquipmentTypeInfoDTO> GetInfoAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, false, cancellationToken);
        return CatalogDtoMapper.ToDto(await FindAsync(id, cancellationToken));
    }

    public async Task<EquipmentTypeInfoDTO> CreateAsync(Guid userId, EquipmentTypeSaveDTO dto, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, true, cancellationToken);
        var type = await PrepareAsync(Guid.NewGuid(), dto, cancellationToken);
        await _equipmentTypeRepository.CreateAsync(type, cancellationToken);
        return CatalogDtoMapper.ToDto(type);
    }

    public async Task<EquipmentTypeInfoDTO> UpdateAsync(Guid userId, Guid id, EquipmentTypeSaveDTO dto, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, true, cancellationToken);
        var existing = await FindAsync(id, cancellationToken);
        var type = await PrepareAsync(id, dto, cancellationToken);
        if (type.Code != existing.Code && await _equipmentTypeRepository.HasEquipmentAsync(id, cancellationToken))
            throw new CatalogConflictException("Нельзя изменить код типа, который используется оборудованием.", "code");
        await _equipmentTypeRepository.UpdateAsync(type, cancellationToken);
        return CatalogDtoMapper.ToDto(type);
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        await _catalogAccessService.EnsureAccessAsync(userId, true, cancellationToken);
        await FindAsync(id, cancellationToken);
        if (await _equipmentTypeRepository.HasEquipmentAsync(id, cancellationToken))
            throw new CatalogConflictException("Нельзя удалить тип, который используется оборудованием.");
        await _equipmentTypeRepository.DeleteAsync(id, cancellationToken);
    }

    private async Task<EquipmentType> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _equipmentTypeRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new CatalogNotFoundException("Тип оборудования не найден.");
    }

    private async Task<EquipmentType> PrepareAsync(Guid id, EquipmentTypeSaveDTO dto, CancellationToken cancellationToken)
    {
        var code = CatalogInput.Code(dto.Code, 32) switch
        {
            "PUMP" => "Pump",
            "MOTOR" => "Motor",
            "PRESSURESENSOR" => "PressureSensor",
            "TANK" => "Tank",
            var other => other
        };
        if (await _equipmentTypeRepository.CodeExistsAsync(code, id, cancellationToken))
            throw new CatalogConflictException("Тип оборудования с таким кодом уже существует.", "code");
        return new EquipmentType { Id = id, Code = code, Name = CatalogInput.RequiredText(dto.Name, "name") };
    }
}
