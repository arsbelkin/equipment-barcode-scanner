using EquipmentScanner.Application.TransferModels.Equipment;

namespace EquipmentScanner.Application.Services.Interfaces;

public interface IEquipmentService
{
    Task<List<EquipmentInfoDTO>> GetAllAsync(Guid userId, EquipmentFilterDTO filter, CancellationToken cancellationToken);
    Task<EquipmentInfoDTO> GetInfoAsync(Guid userId, Guid id, CancellationToken cancellationToken);
    Task<EquipmentInfoDTO> CreateAsync(Guid userId, EquipmentSaveDTO dto, CancellationToken cancellationToken);
    Task<EquipmentInfoDTO> UpdateAsync(Guid userId, Guid id, EquipmentSaveDTO dto, CancellationToken cancellationToken);
    Task DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken);
}
