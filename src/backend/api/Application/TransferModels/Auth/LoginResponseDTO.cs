using EquipmentScanner.Application.TransferModels.User;

namespace EquipmentScanner.Application.TransferModels.Auth;

public class LoginResponseDTO
{
    public string AccessToken { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public UserInfoDTO User { get; set; } = new UserInfoDTO();

    public string TokenType { get; set; } = "Bearer";
}
