using EquipmentScanner.Application.TransferModels.Recognition;

namespace EquipmentScanner.Application.Services.Interfaces;

public interface IRecognitionResultService
{
    Task ApplyResultAsync(RecognitionResultDTO result, CancellationToken cancellationToken);
}
