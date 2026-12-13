using EquipmentScanner.Infrastructure.Contexts;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EquipmentScanner.Infrastructure.HealthChecks;

public sealed class PostgresHealthCheck(EquipmentScannerDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("PostgreSQL is unavailable.");
    }
}
