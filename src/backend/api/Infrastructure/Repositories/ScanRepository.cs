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

    public async Task<List<ScanRequest>> GetScansByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var scans = await _dbContext.ScanRequests.AsNoTracking()
            .Include(scan => scan.Codes)
            .Where(scan => scan.UserId == userId)
            .OrderByDescending(scan => scan.CreatedTime)
            .ThenByDescending(scan => scan.Id)
            .ToListAsync(cancellationToken);
        return scans;
    }

    public async Task<ScanRequest?> GetScanByIdAsync(
        Guid scanId, Guid userId, CancellationToken cancellationToken)
    {
        var scan = await _dbContext.ScanRequests.AsNoTracking()
            .Include(scan => scan.Codes)
            .SingleOrDefaultAsync(scan => scan.Id == scanId && scan.UserId == userId, cancellationToken);
        return scan;
    }

    public async Task<bool> UpdateScanNameAsync(Guid scanId, Guid userId, string name, CancellationToken cancellationToken)
    {
        var updated = await _dbContext.ScanRequests
            .Where(scan => scan.Id == scanId && scan.UserId == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(scan => scan.Name, name), cancellationToken);
        return updated > 0;
    }

    public async Task<bool> DeleteScanAsync(Guid scanId, Guid userId, CancellationToken cancellationToken)
    {
        var deleted = await _dbContext.ScanRequests
            .Where(scan => scan.Id == scanId && scan.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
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

    public async Task<bool> SaveRecognitionResultAsync(Guid scanId, ScanStatus status, IReadOnlyList<ScanCode> codes,
        string? error, CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var updated = await _dbContext.ScanRequests
            .Where(scan => scan.Id == scanId && (scan.Status == ScanStatus.Uploaded || scan.Status == ScanStatus.Queued))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(scan => scan.Status, status)
                .SetProperty(scan => scan.Error, error)
                .SetProperty(scan => scan.CompletedTime, DateTime.UtcNow), cancellationToken);
        if (updated == 0)
            return false;

        var texts = codes.Select(code => code.Text).Distinct().ToArray();
        var equipmentIds = await _dbContext.Equipment.AsNoTracking()
            .Where(equipment => texts.Contains(equipment.Code))
            .ToDictionaryAsync(equipment => equipment.Code, equipment => equipment.Id, cancellationToken);
        foreach (var code in codes)
        {
            code.ScanRequestId = scanId;
            code.EquipmentId = equipmentIds.TryGetValue(code.Text, out var equipmentId) ? equipmentId : null;
        }

        _dbContext.ScanCodes.AddRange(codes);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task MarkScanAsQueuedAsync(Guid scanId, CancellationToken cancellationToken)
    {
        await _dbContext.ScanRequests
            .Where(scan => scan.Id == scanId && scan.Status == ScanStatus.Uploaded)
            .ExecuteUpdateAsync(setters => setters.SetProperty(scan => scan.Status, ScanStatus.Queued),
                cancellationToken);
    }
}
