using System.ComponentModel.DataAnnotations;

namespace EquipmentScanner.Application.Configurations;

public class PhotoStorageOptions
{
    public const string SectionName = "PhotoStorage";
    public const long MaxFileSize = 10 * 1024 * 1024;
    public const long MaxRequestSize = MaxFileSize + 64 * 1024;

    [Required]
    public string RootPath { get; set; } = "Storage/Photos";
}
