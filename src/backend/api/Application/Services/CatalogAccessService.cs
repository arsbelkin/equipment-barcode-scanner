using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Repositories.Interfaces;

namespace EquipmentScanner.Application.Services;

public class CatalogAccessService
{
    private readonly IUserRepository _userRepository;

    public CatalogAccessService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task EnsureAccessAsync(Guid userId, bool requireAdmin, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
            throw new NotValidUserException();
        if (requireAdmin && !user.IsAdmin)
            throw new CatalogForbiddenException();
    }
}
