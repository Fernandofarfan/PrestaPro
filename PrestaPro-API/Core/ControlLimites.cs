using Microsoft.EntityFrameworkCore;
using PrestaPro.Models;

namespace PrestaPro.Core;

/// <summary>
/// Control de límites comerciales configurados por el SuperAdmin por empresa.
/// </summary>
public static class ControlLimites
{
    /// <summary>
    /// Valida que un cobro en efectivo no deje al cobrador con más efectivo en mano
    /// (cobrado y aún no rendido a bóveda) que el límite configurado en la empresa.
    /// Un límite menor o igual a 0 desactiva el control.
    /// </summary>
    public static async Task ValidarLimiteEfectivoCobradorAsync(
        this PrestaProContext context,
        int empresaId,
        int cobradorId,
        int idMedioPago,
        decimal montoEfectivo,
        CancellationToken cancellationToken = default)
    {
        if (cobradorId <= 0 || montoEfectivo <= 0) return;

        var limite = (await context.Prestamistas
                .Where(p => p.Id == empresaId)
                .Select(p => (decimal?)p.LimiteEfectivoCobrador)
                .FirstOrDefaultAsync(cancellationToken)) ?? 0m;
        if (limite <= 0) return;

        var mediosEfectivo = (await context.MediosDePagos.ToListAsync(cancellationToken))
            .Where(m => m.Descripcion.Contains("Efectivo", StringComparison.OrdinalIgnoreCase))
            .Select(m => m.IdMedioPago)
            .ToList();
        if (!mediosEfectivo.Contains(idMedioPago)) return;

        var efectivoEnMano = await context.Pagos
            .Where(p => p.IdUsuarioCobrador == cobradorId
                     && p.Estado == "Aprobado"
                     && p.IdEntregaBoveda == null
                     && p.IdCuotaNavigation != null
                     && p.IdCuotaNavigation.IdPrestamoNavigation.IdPrestamista == empresaId
                     && mediosEfectivo.Contains(p.IdMedioPago))
            .SumAsync(p => (decimal?)p.Monto, cancellationToken) ?? 0m;

        if (efectivoEnMano + montoEfectivo > limite)
        {
            throw new InvalidOperationException(
                $"El cobro dejaría al cobrador con ${efectivoEnMano + montoEfectivo:N0} en efectivo en mano, superando el límite de ${limite:N0}. Debe rendir el dinero a bóveda antes de continuar.");
        }
    }
}
