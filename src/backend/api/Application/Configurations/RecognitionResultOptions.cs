using System.ComponentModel.DataAnnotations;

namespace EquipmentScanner.Application.Configurations;

public class RecognitionResultOptions
{
    public const string SectionName = "RecognitionResult";
    public bool Enabled { get; set; } = true;

    [Range(1, 3600)]
    public int RetryDelaySeconds { get; set; } = 5;
}
