using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Domain.Models;
using EquipmentScanner.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace EquipmentScanner.Infrastructure.Repositories;

public class ScanRepository : IScanRepository
{
    private readonly EquipmentScannerDbContext _dbContext;

    public ScanRepository(EquipmentScannerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task CreateScanAsync(ScanRequest scan, CancellationToken cancellationToken)
    {
        _dbContext.ScanRequests.Add(scan);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ScanRequest?> GetScanByIdAsync(
        Guid scanId, Guid userId, CancellationToken cancellationToken)
    {
        var scan = await _dbContext.ScanRequests.AsNoTracking()
            .SingleOrDefaultAsync(scan => scan.Id == scanId && scan.UserId == userId, cancellationToken);
        return scan;
    }
}
