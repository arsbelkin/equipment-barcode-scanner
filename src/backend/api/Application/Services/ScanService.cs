using EquipmentScanner.Application.Configurations;
using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.Scan;
using EquipmentScanner.Domain.Enums;
using EquipmentScanner.Domain.Models;

namespace EquipmentScanner.Application.Services;

public class ScanService : IScanService
{
    private readonly IScanRepository _scanRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPhotoStorage _photoStorage;
    private readonly ILogger<ScanService> _logger;

    public ScanService(
        IScanRepository scanRepository,
        IUserRepository userRepository,
        IPhotoStorage photoStorage,
        ILogger<ScanService> logger)
    {
        _scanRepository = scanRepository;
        _userRepository = userRepository;
        _photoStorage = photoStorage;
        _logger = logger;
    }

    public async Task<ScanInfoDTO> CreateScanAsync(
        Guid userId, ScanCreateDTO dto, CancellationToken cancellationToken)
    {
        await CheckUserAsync(userId, cancellationToken);
        var file = dto.File;
        if (file == null || file.Length == 0)
            throw new InvalidPhotoException("Выберите непустую фотографию.");
        if (file.Length > PhotoStorageOptions.MaxFileSize)
            throw new PhotoTooLargeException();

        var originalFileName = Path.GetFileName(file.FileName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(originalFileName) || originalFileName.Length > 255
            || originalFileName.Any(char.IsControl))
            throw new InvalidPhotoException("Некорректное имя фотографии.");

        var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        var contentType = await GetContentTypeAsync(file, extension, cancellationToken);
        var scan = new ScanRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = originalFileName,
            OriginalFileName = originalFileName,
            StoredFileName = Guid.NewGuid().ToString("N") + (contentType == "image/png" ? ".png" : ".jpg"),
            ContentType = contentType,
            Size = file.Length,
            CreatedTime = DateTime.UtcNow,
            Status = ScanStatus.Uploaded
        };

        await using (var content = file.OpenReadStream())
        {
            await _photoStorage.SavePhotoAsync(scan.StoredFileName, content, cancellationToken);
        }

        try
        {
            await _scanRepository.CreateScanAsync(scan, cancellationToken);
        }
        catch
        {
            try
            {
                _photoStorage.DeletePhoto(scan.StoredFileName);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Не удалось удалить фотографию после ошибки сохранения записи {ScanId}", scan.Id);
            }

            throw;
        }

        return GetScanInfo(scan);
    }

    public async Task<List<ScanInfoDTO>> GetScansAsync(Guid userId, CancellationToken cancellationToken)
    {
        await CheckUserAsync(userId, cancellationToken);
        var scans = await _scanRepository.GetScansByUserIdAsync(userId, cancellationToken);
        return scans.Select(GetScanInfo).ToList();
    }

    public async Task<ScanInfoDTO> GetScanInfoAsync(
        Guid userId, Guid scanId, CancellationToken cancellationToken)
    {
        var scan = await GetUserScanAsync(userId, scanId, cancellationToken);
        return GetScanInfo(scan);
    }

    public async Task<ScanPhotoDTO> GetScanPhotoAsync(
        Guid userId, Guid scanId, CancellationToken cancellationToken)
    {
        var scan = await GetUserScanAsync(userId, scanId, cancellationToken);
        return new ScanPhotoDTO
        {
            Content = _photoStorage.OpenPhoto(scan.StoredFileName),
            ContentType = scan.ContentType
        };
    }

    public async Task<ScanInfoDTO> UpdateScanAsync(
        Guid userId, Guid scanId, ScanUpdateDTO dto, CancellationToken cancellationToken)
    {
        await CheckUserAsync(userId, cancellationToken);
        var name = dto.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 255 || name.Any(char.IsControl))
            throw new InvalidScanNameException();

        if (!await _scanRepository.UpdateScanNameAsync(scanId, userId, name, cancellationToken))
            throw new NotValidScanException();

        var scan = await _scanRepository.GetScanByIdAsync(scanId, userId, cancellationToken)
            ?? throw new NotValidScanException();
        return GetScanInfo(scan);
    }

    public async Task DeleteScanAsync(Guid userId, Guid scanId, CancellationToken cancellationToken)
    {
        var scan = await GetUserScanAsync(userId, scanId, cancellationToken);
        if (!await _scanRepository.DeleteScanAsync(scanId, userId, cancellationToken))
            throw new NotValidScanException();

        // Remove the database record first so a late worker result cannot recreate its codes.
        try
        {
            _photoStorage.DeletePhoto(scan.StoredFileName);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Не удалось удалить фотографию удалённой задачи {ScanId}", scan.Id);
        }
    }

    private async Task CheckUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
            throw new NotValidUserException();
    }

    private async Task<ScanRequest> GetUserScanAsync(
        Guid userId, Guid scanId, CancellationToken cancellationToken)
    {
        await CheckUserAsync(userId, cancellationToken);
        var scan = await _scanRepository.GetScanByIdAsync(scanId, userId, cancellationToken);
        if (scan == null)
            throw new NotValidScanException();

        return scan;
    }

    private static async Task<string> GetContentTypeAsync(
        IFormFile file, string extension, CancellationToken cancellationToken)
    {
        if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            throw new UnsupportedPhotoFormatException();

        var header = new byte[8];
        await using var content = file.OpenReadStream();
        var bytesRead = await content.ReadAtLeastAsync(header, header.Length, false, cancellationToken);
        if (bytesRead == header.Length)
        {
            if (extension == ".png" && header.AsSpan().SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
                return "image/png";
            if ((extension == ".jpg" || extension == ".jpeg") && header[0] == 255 && header[1] == 216 && header[2] == 255)
                return "image/jpeg";
        }

        throw new UnsupportedPhotoFormatException();
    }

    private static ScanInfoDTO GetScanInfo(ScanRequest scan)
    {
        return new ScanInfoDTO
        {
            Id = scan.Id,
            Name = scan.Name,
            OriginalFileName = scan.OriginalFileName,
            ContentType = scan.ContentType,
            Size = scan.Size,
            CreatedTime = scan.CreatedTime,
            Status = scan.Status,
            Codes = scan.Codes.OrderBy(code => code.Position).Select(code => new ScanCodeInfoDTO
            {
                Text = code.Text, Format = code.Format, EquipmentId = code.EquipmentId
            }).ToList(),
            Error = scan.Error,
            CompletedTime = scan.CompletedTime
        };
    }
}
