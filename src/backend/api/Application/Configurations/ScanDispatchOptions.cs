using System.ComponentModel.DataAnnotations;

namespace EquipmentScanner.Application.Configurations;

public class ScanDispatchOptions
{
    public const string SectionName = "ScanDispatch";

    public bool Enabled { get; set; } = true;

    [Range(1, 3600)]
    public int PollIntervalSeconds { get; set; } = 2;

    [Range(1, 3600)]
    public int RetryDelaySeconds { get; set; } = 10;

    [Range(1, 1000)]
    public int BatchSize { get; set; } = 20;
}
