using EquipmentScanner.Application.Configurations;
using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace EquipmentScanner.Infrastructure.Storage;

public class LocalPhotoStorage : IPhotoStorage
{
    private readonly string _rootPath;
    private readonly ILogger<LocalPhotoStorage> _logger;

    public LocalPhotoStorage(
        IOptions<PhotoStorageOptions> options,
        IWebHostEnvironment environment,
        ILogger<LocalPhotoStorage> logger)
    {
        _rootPath = Path.GetFullPath(options.Value.RootPath, environment.ContentRootPath);
        _logger = logger;
    }

    public async Task SavePhotoAsync(
        string storedFileName, Stream content, CancellationToken cancellationToken)
    {
        var path = GetPhotoPath(storedFileName);
        Directory.CreateDirectory(_rootPath);

        await using var destination = new FileStream(
            path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous);
        try
        {
            await content.CopyToAsync(destination, cancellationToken);
            await destination.FlushAsync(cancellationToken);
        }
        catch
        {
            await destination.DisposeAsync();
            try
            {
                File.Delete(path);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Не удалось удалить незавершённую фотографию {FileName}", storedFileName);
            }

            throw;
        }
    }

    public Stream OpenPhoto(string storedFileName)
    {
        var path = GetPhotoPath(storedFileName);
        try
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
                81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        }
        catch (FileNotFoundException)
        {
            throw new NotValidScanException();
        }
        catch (DirectoryNotFoundException)
        {
            throw new NotValidScanException();
        }
    }

    public void DeletePhoto(string storedFileName)
    {
        File.Delete(GetPhotoPath(storedFileName));
    }

    private string GetPhotoPath(string storedFileName)
    {
        var extension = Path.GetExtension(storedFileName);
        var name = Path.GetFileNameWithoutExtension(storedFileName);
        if ((extension != ".jpg" && extension != ".png") || !Guid.TryParseExact(name, "N", out _)
            || storedFileName != name + extension)
            throw new InvalidOperationException("Некорректный ключ фотографии в хранилище.");

        return Path.Combine(_rootPath, storedFileName);
    }
}
