using EquipmentScanner.Application.TransferModels.ProductionObject;

namespace EquipmentScanner.Application.Services.Interfaces;

public interface IProductionObjectService
{
    Task<List<ProductionObjectInfoDTO>> GetAllAsync(Guid userId, CancellationToken cancellationToken);
    Task<ProductionObjectInfoDTO> GetInfoAsync(Guid userId, Guid id, CancellationToken cancellationToken);
    Task<ProductionObjectInfoDTO> CreateAsync(Guid userId, ProductionObjectSaveDTO dto, CancellationToken cancellationToken);
    Task<ProductionObjectInfoDTO> UpdateAsync(Guid userId, Guid id, ProductionObjectSaveDTO dto, CancellationToken cancellationToken);
    Task DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken);
}
