using EquipmentScanner.Application.TransferModels.Recognition;

namespace EquipmentScanner.Application.Services.Interfaces;

public interface IRecognitionRequestPublisher
{
    Task PublishAsync(RecognitionRequestDTO request, CancellationToken cancellationToken);
}
