using System.ComponentModel.DataAnnotations;

namespace EquipmentScanner.Application.TransferModels.Auth;

public class UserRegisterDTO
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string Password { get; set; } = string.Empty;
    
    [Required]
    [StringLength(128)]
    public string Password2 { get; set; } = string.Empty;
}
