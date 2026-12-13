using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Domain.Enums;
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

    public async Task<List<ScanRequest>> GetPendingScansAsync(int limit, CancellationToken cancellationToken)
    {
        var scans = await _dbContext.ScanRequests.AsNoTracking()
            .Where(scan => scan.Status == ScanStatus.Uploaded)
            .OrderBy(scan => scan.CreatedTime)
            .ThenBy(scan => scan.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
        return scans;
    }

    public async Task MarkScanAsQueuedAsync(Guid scanId, CancellationToken cancellationToken)
    {
        await _dbContext.ScanRequests
            .Where(scan => scan.Id == scanId && scan.Status == ScanStatus.Uploaded)
            .ExecuteUpdateAsync(setters => setters.SetProperty(scan => scan.Status, ScanStatus.Queued),
                cancellationToken);
    }
}
