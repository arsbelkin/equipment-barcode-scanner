using System.ComponentModel.DataAnnotations;

namespace EquipmentScanner.Application.Configurations;

public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    [Required]
    public string HostName { get; set; } = "localhost";

    [Range(1, 65535)]
    public int Port { get; set; } = 5672;

    [Required]
    public string UserName { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string VirtualHost { get; set; } = "/";

    [Required]
    public string RequestQueue { get; set; } = "recognition.requests";

    [Required]
    public string ResultQueue { get; set; } = "recognition.results";

    [Required]
    public string FailedResultQueue { get; set; } = "recognition.results.failed";

    [Range(1, 120)]
    public int PublishTimeoutSeconds { get; set; } = 10;
}
