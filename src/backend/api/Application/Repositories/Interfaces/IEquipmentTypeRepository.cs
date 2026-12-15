using EquipmentScanner.Domain.Models;

namespace EquipmentScanner.Application.Repositories.Interfaces;

public interface IEquipmentTypeRepository
{
    Task<List<EquipmentType>> GetAllAsync(CancellationToken cancellationToken);
    Task<EquipmentType?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(string code, Guid? excludedId, CancellationToken cancellationToken);
    Task<bool> HasEquipmentAsync(Guid id, CancellationToken cancellationToken);
    Task CreateAsync(EquipmentType equipmentType, CancellationToken cancellationToken);
    Task UpdateAsync(EquipmentType equipmentType, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
