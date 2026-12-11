using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PrestaPro.Models;
using PrestaPro.Models.Enums;

namespace PrestaPro.Services.Implementations;

public class CuotasBackgroundWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CuotasBackgroundWorker> _logger;

    public CuotasBackgroundWorker(IServiceProvider serviceProvider, ILogger<CuotasBackgroundWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("🚀 CuotasBackgroundWorker iniciado.");

        // Ejecutar inmediatamente al inicio
        await ProcesarCuotasVencidas(stoppingToken);

        // Luego ejecutar periódicamente cada 1 hora
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await ProcesarCuotasVencidas(stoppingToken);
        }
    }

    private async Task ProcesarCuotasVencidas(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<PrestaProContext>();

            var today = GetBusinessToday();

            // Obtener cuotas pendientes cuyo vencimiento ya haya alcanzado la fecha de hoy
            var cuotasVencidas = await context.Cuotas
                .IgnoreQueryFilters()
                .Include(c => c.IdPrestamoNavigation)
                .Where(c => c.IdEstado == (int)EstadoCuota.Pendiente &&
                            c.FecVto <= today &&
                            c.IdPrestamoNavigation.IdEstado == (int)EstadoPrestamo.Activo)
                .ToListAsync(stoppingToken);

            int count = 0;
            foreach (var cuota in cuotasVencidas)
            {
                var diasGracia = cuota.IdPrestamoNavigation?.DiasGracia ?? 0;
                var fechaLimite = cuota.FecVto.Date.AddDays(diasGracia);

                if (fechaLimite < today)
                {
                    cuota.IdEstado = (int)EstadoCuota.Vencida;
                    count++;
                }
            }

            if (count > 0)
            {
                await context.SaveChangesAsync(stoppingToken);
                _logger.LogInformation("⏰ CuotasBackgroundWorker: Se actualizaron {Count} cuotas a estado 'Vencida' respetando días de gracia.", count);
            }

            var registrosVencidos = await context.IdempotencyRecords
                .Where(r => r.ExpiresAt < DateTime.UtcNow)
                .ExecuteDeleteAsync(stoppingToken);
            if (registrosVencidos > 0)
            {
                _logger.LogInformation("CuotasBackgroundWorker: se depuraron {Count} registros de idempotencia vencidos.", registrosVencidos);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error en CuotasBackgroundWorker procesando cuotas vencidas.");
        }
    }

    private static DateTime GetBusinessToday()
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById("Argentina Standard Time");
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz).Date;
        }
        catch
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz).Date;
            }
            catch
            {
                return DateTime.UtcNow.AddHours(-3).Date;
            }
        }
    }
}

