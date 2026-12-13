using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Domain.Models;
using EquipmentScanner.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EquipmentScanner.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly EquipmentScannerDbContext _dbContext;

    public UserRepository(EquipmentScannerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> CheckUserByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return await _dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken);
    }

    public async Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var user = await _dbContext.Users.SingleOrDefaultAsync(
            user => user.Email == email, cancellationToken);

        return user;
    }

    public async Task<User?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _dbContext.Users.AsNoTracking().SingleOrDefaultAsync(
            user => user.Id == userId, cancellationToken);

        return user;
    }

    public async Task CreateUserAsync(User user, CancellationToken cancellationToken)
    {
        _dbContext.Users.Add(user);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Users_Email" })
        {
            _dbContext.Entry(user).State = EntityState.Detached;
            throw new ExistedEmailException();
        }
    }

    public async Task UpdatePasswordHashAsync(User user, CancellationToken cancellationToken)
    {
        if (_dbContext.Entry(user).State == EntityState.Detached)
            _dbContext.Users.Attach(user);

        _dbContext.Entry(user).Property(entity => entity.PasswordHash).IsModified = true;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
