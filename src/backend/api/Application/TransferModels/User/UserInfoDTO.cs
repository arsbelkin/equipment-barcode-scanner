namespace EquipmentScanner.Application.TransferModels.User;

public class UserInfoDTO
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public DateTime CreatedTime { get; set; }

    public bool IsAdmin { get; set; }
}
