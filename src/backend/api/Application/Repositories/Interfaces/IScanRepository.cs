using EquipmentScanner.Domain.Models;

namespace EquipmentScanner.Application.Repositories.Interfaces;

public interface IScanRepository
{
    Task CreateScanAsync(ScanRequest scan, CancellationToken cancellationToken);
    Task<ScanRequest?> GetScanByIdAsync(Guid scanId, Guid userId, CancellationToken cancellationToken);
    Task<List<ScanRequest>> GetPendingScansAsync(int limit, CancellationToken cancellationToken);
    Task MarkScanAsQueuedAsync(Guid scanId, CancellationToken cancellationToken);
}
