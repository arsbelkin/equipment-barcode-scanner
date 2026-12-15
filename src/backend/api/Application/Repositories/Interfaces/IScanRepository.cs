using EquipmentScanner.Domain.Models;
using EquipmentScanner.Domain.Enums;

namespace EquipmentScanner.Application.Repositories.Interfaces;

public interface IScanRepository
{
    Task CreateScanAsync(ScanRequest scan, CancellationToken cancellationToken);
    Task<List<ScanRequest>> GetScansByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<ScanRequest?> GetScanByIdAsync(Guid scanId, Guid userId, CancellationToken cancellationToken);
    Task<bool> UpdateScanNameAsync(Guid scanId, Guid userId, string name, CancellationToken cancellationToken);
    Task<bool> DeleteScanAsync(Guid scanId, Guid userId, CancellationToken cancellationToken);
    Task<List<ScanRequest>> GetPendingScansAsync(int limit, CancellationToken cancellationToken);
    Task MarkScanAsQueuedAsync(Guid scanId, CancellationToken cancellationToken);
    Task<bool> SaveRecognitionResultAsync(Guid scanId, ScanStatus status, IReadOnlyList<ScanCode> codes, string? error,
        CancellationToken cancellationToken);
}
