using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TuCredito.Models;

namespace TuCredito.Services.Implementations;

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
            var context = scope.ServiceProvider.GetRequiredService<TuCreditoContext>();

            var today = DateTime.Today;

            // Marcar cuotas vencidas (1 = Pendiente -> 3 = Vencida)
            var count = await context.Cuotas
                .Where(c => c.IdEstado == 1 && c.FecVto.Date < today)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.IdEstado, 3), stoppingToken);

            if (count > 0)
            {
                _logger.LogInformation("⏰ CuotasBackgroundWorker: Se actualizaron {Count} cuotas a estado 'Vencida'.", count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error en CuotasBackgroundWorker procesando cuotas vencidas.");
        }
    }
}
