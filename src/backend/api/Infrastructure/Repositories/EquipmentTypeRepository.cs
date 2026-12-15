using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Domain.Models;
using EquipmentScanner.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace EquipmentScanner.Infrastructure.Repositories;

public class EquipmentTypeRepository : IEquipmentTypeRepository
{
    private readonly EquipmentScannerDbContext _dbContext;

    public EquipmentTypeRepository(EquipmentScannerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<EquipmentType>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.EquipmentTypes.AsNoTracking().OrderBy(type => type.Code).ToListAsync(cancellationToken);
    }

    public async Task<EquipmentType?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.EquipmentTypes.AsNoTracking().SingleOrDefaultAsync(type => type.Id == id, cancellationToken);
    }

    public async Task<bool> CodeExistsAsync(string code, Guid? excludedId, CancellationToken cancellationToken)
    {
        return await _dbContext.EquipmentTypes.AnyAsync(
            type => type.Code.ToUpper() == code.ToUpper() && type.Id != excludedId, cancellationToken);
    }

    public async Task<bool> HasEquipmentAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Equipment.AnyAsync(equipment => equipment.EquipmentTypeId == id, cancellationToken);
    }

    public async Task CreateAsync(EquipmentType equipmentType, CancellationToken cancellationToken)
    {
        _dbContext.Entry(equipmentType).State = EntityState.Added;
        await CatalogDbChanges.SaveAsync(_dbContext, cancellationToken);
    }

    public async Task UpdateAsync(EquipmentType equipmentType, CancellationToken cancellationToken)
    {
        _dbContext.Entry(equipmentType).State = EntityState.Modified;
        await CatalogDbChanges.SaveAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        _dbContext.Entry(new EquipmentType { Id = id }).State = EntityState.Deleted;
        await CatalogDbChanges.SaveAsync(_dbContext, cancellationToken);
    }
}
