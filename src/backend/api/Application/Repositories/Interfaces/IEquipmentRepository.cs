using EquipmentScanner.Domain.Models;

namespace EquipmentScanner.Application.Repositories.Interfaces;

public interface IEquipmentRepository
{
    Task<List<Equipment>> GetAllAsync(Guid? equipmentTypeId, Guid? productionObjectId, CancellationToken cancellationToken);
    Task<Equipment?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(string code, Guid? excludedId, CancellationToken cancellationToken);
    Task CreateAsync(Equipment equipment, CancellationToken cancellationToken);
    Task UpdateAsync(Equipment equipment, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
