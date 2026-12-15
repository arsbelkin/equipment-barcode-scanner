using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Domain.Models;
using EquipmentScanner.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace EquipmentScanner.Infrastructure.Repositories;

public class ProductionObjectRepository : IProductionObjectRepository
{
    private readonly EquipmentScannerDbContext _dbContext;

    public ProductionObjectRepository(EquipmentScannerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<ProductionObject>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.ProductionObjects.AsNoTracking().OrderBy(item => item.Code).ToListAsync(cancellationToken);
    }

    public async Task<ProductionObject?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.ProductionObjects.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    public async Task<bool> CodeExistsAsync(string code, Guid? excludedId, CancellationToken cancellationToken)
    {
        return await _dbContext.ProductionObjects.AnyAsync(
            item => item.Code.ToUpper() == code.ToUpper() && item.Id != excludedId, cancellationToken);
    }

    public async Task<bool> HasEquipmentAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Equipment.AnyAsync(equipment => equipment.ProductionObjectId == id, cancellationToken);
    }

    public async Task CreateAsync(ProductionObject productionObject, CancellationToken cancellationToken)
    {
        _dbContext.Entry(productionObject).State = EntityState.Added;
        await CatalogDbChanges.SaveAsync(_dbContext, cancellationToken);
    }

    public async Task UpdateAsync(ProductionObject productionObject, CancellationToken cancellationToken)
    {
        _dbContext.Entry(productionObject).State = EntityState.Modified;
        await CatalogDbChanges.SaveAsync(_dbContext, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        _dbContext.Entry(new ProductionObject { Id = id }).State = EntityState.Deleted;
        await CatalogDbChanges.SaveAsync(_dbContext, cancellationToken);
    }
}
