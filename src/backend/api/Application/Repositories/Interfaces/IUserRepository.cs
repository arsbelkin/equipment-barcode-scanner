using EquipmentScanner.Domain.Models;

namespace EquipmentScanner.Application.Repositories.Interfaces;

public interface IUserRepository
{
    public Task<bool> CheckUserByEmailAsync(string email, CancellationToken cancellationToken);
    public Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken);
    public Task<User?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken);
    public Task CreateUserAsync(User user, CancellationToken cancellationToken);
    public Task UpdatePasswordHashAsync(User user, CancellationToken cancellationToken);
}
