using Microsoft.Extensions.Diagnostics.HealthChecks;
using PrestaPro.Models;

namespace PrestaPro.Core;

public class DatabaseHealthCheck : IHealthCheck
{
    private readonly PrestaProContext _context;

    public DatabaseHealthCheck(PrestaProContext context)
    {
        _context = context;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("La base de datos responde correctamente.")
                : HealthCheckResult.Unhealthy("No es posible conectar con la base de datos.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Error verificando la base de datos.", ex);
        }
    }
}
