using EquipmentScanner.Application.TransferModels.Auth;
using EquipmentScanner.Application.TransferModels.User;

namespace EquipmentScanner.Application.Services.Interfaces;

public interface IAuthService
{
    public Task<LoginResponseDTO> RegisterUserAsync(UserRegisterDTO dto, CancellationToken cancellationToken);
    public Task<LoginResponseDTO> LoginAsync(UserLoginDTO dto, CancellationToken cancellationToken);
    public Task<UserInfoDTO> GetUserInfoAsync(Guid userId, CancellationToken cancellationToken);
}
