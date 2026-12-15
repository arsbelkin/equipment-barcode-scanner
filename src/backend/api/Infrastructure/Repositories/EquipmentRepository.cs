using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Domain.Models;
using EquipmentScanner.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace EquipmentScanner.Infrastructure.Repositories;

public class EquipmentRepository : IEquipmentRepository
{
    private readonly EquipmentScannerDbContext _dbContext;

    public EquipmentRepository(EquipmentScannerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<Equipment>> GetAllAsync(Guid? equipmentTypeId, Guid? productionObjectId, CancellationToken cancellationToken)
    {
        var query = _dbContext.Equipment.AsNoTracking()
            .Include(equipment => equipment.EquipmentType).Include(equipment => equipment.ProductionObject).AsQueryable();
        if (equipmentTypeId.HasValue)
            query = query.Where(equipment => equipment.EquipmentTypeId == equipmentTypeId);
        if (productionObjectId.HasValue)
            query = query.Where(equipment => equipment.ProductionObjectId == productionObjectId);
        return await query.OrderBy(equipment => equipment.Code).ToListAsync(cancellationToken);
    }

    public async Task<Equipment?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Equipment.AsNoTracking()
            .Include(equipment => equipment.EquipmentType).Include(equipment => equipment.ProductionObject)
            .SingleOrDefaultAsync(equipment => equipment.Id == id, cancellationToken);
    }

    public async Task<bool> CodeExistsAsync(string code, Guid? excludedId, CancellationToken cancellationToken)
    {
        return await _dbContext.Equipment.AnyAsync(
            equipment => equipment.Code.ToUpper() == code.ToUpper() && equipment.Id != excludedId, cancellationToken);
    }

    public async Task CreateAsync(Equipment equipment, CancellationToken cancellationToken)
    {
        _dbContext.Entry(equipment).State = EntityState.Added;
        await CatalogDbChanges.SaveAsync(_dbContext, cancellationToken);
    }

    public async Task UpdateAsync(Equipment equipment, CancellationToken cancellationToken)
    {
        _dbContext.Entry(equipment).State = EntityState.Modified;
        await CatalogDbChanges.SaveAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        _dbContext.Entry(new Equipment { Id = id }).State = EntityState.Deleted;
        await CatalogDbChanges.SaveAsync(_dbContext, cancellationToken);
    }
}
