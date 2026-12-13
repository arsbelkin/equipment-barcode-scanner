namespace EquipmentScanner.Application.Services.Interfaces;

public interface IPhotoStorage
{
    Task SavePhotoAsync(string storedFileName, Stream content, CancellationToken cancellationToken);
    Stream OpenPhoto(string storedFileName);
    void DeletePhoto(string storedFileName);
}
