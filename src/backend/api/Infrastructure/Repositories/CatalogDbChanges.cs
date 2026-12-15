using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EquipmentScanner.Infrastructure.Repositories;

internal static class CatalogDbChanges
{
    public static async Task SaveAsync(EquipmentScannerDbContext dbContext, CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new CatalogNotFoundException("Запись каталога больше не существует.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName:
                   "IX_Equipment_Code" or "IX_EquipmentTypes_Code" or "IX_ProductionObjects_Code" })
        {
            throw new CatalogConflictException("Код уже используется.", "code");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation })
        {
            throw new CatalogConflictException("Операция невозможна: связанные записи были изменены или используются в каталоге.");
        }
    }
}
