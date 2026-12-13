namespace EquipmentScanner.Application.Services.Interfaces;

public interface IScanDispatchService
{
    Task DispatchPendingScansAsync(CancellationToken cancellationToken);
}
