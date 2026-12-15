using EquipmentScanner.Application.TransferModels.EquipmentType;

namespace EquipmentScanner.Application.Services.Interfaces;

public interface IEquipmentTypeService
{
    Task<List<EquipmentTypeInfoDTO>> GetAllAsync(Guid userId, CancellationToken cancellationToken);
    Task<EquipmentTypeInfoDTO> GetInfoAsync(Guid userId, Guid id, CancellationToken cancellationToken);
    Task<EquipmentTypeInfoDTO> CreateAsync(Guid userId, EquipmentTypeSaveDTO dto, CancellationToken cancellationToken);
    Task<EquipmentTypeInfoDTO> UpdateAsync(Guid userId, Guid id, EquipmentTypeSaveDTO dto, CancellationToken cancellationToken);
    Task DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken);
}
