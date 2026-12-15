using EquipmentScanner.Domain.Models;

namespace EquipmentScanner.Application.Repositories.Interfaces;

public interface IProductionObjectRepository
{
    Task<List<ProductionObject>> GetAllAsync(CancellationToken cancellationToken);
    Task<ProductionObject?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(string code, Guid? excludedId, CancellationToken cancellationToken);
    Task<bool> HasEquipmentAsync(Guid id, CancellationToken cancellationToken);
    Task CreateAsync(ProductionObject productionObject, CancellationToken cancellationToken);
    Task UpdateAsync(ProductionObject productionObject, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
