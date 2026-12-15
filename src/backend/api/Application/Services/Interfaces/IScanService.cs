using EquipmentScanner.Application.TransferModels.Scan;

namespace EquipmentScanner.Application.Services.Interfaces;

public interface IScanService
{
    Task<ScanInfoDTO> CreateScanAsync(Guid userId, ScanCreateDTO dto, CancellationToken cancellationToken);
    Task<List<ScanInfoDTO>> GetScansAsync(Guid userId, CancellationToken cancellationToken);
    Task<ScanInfoDTO> GetScanInfoAsync(Guid userId, Guid scanId, CancellationToken cancellationToken);
    Task<ScanPhotoDTO> GetScanPhotoAsync(Guid userId, Guid scanId, CancellationToken cancellationToken);
    Task<ScanInfoDTO> UpdateScanAsync(Guid userId, Guid scanId, ScanUpdateDTO dto, CancellationToken cancellationToken);
    Task DeleteScanAsync(Guid userId, Guid scanId, CancellationToken cancellationToken);
}
