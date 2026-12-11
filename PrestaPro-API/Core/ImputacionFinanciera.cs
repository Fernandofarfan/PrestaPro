using Microsoft.EntityFrameworkCore;
using PrestaPro.Models;

namespace PrestaPro.Core;

/// <summary>
/// Reglas de imputación compartidas por todos los flujos de cobro. Como los pagos se imputan en cascada
/// (1° mora, 2° interés compensatorio, 3° capital), el saldo pendiente de una cuota siempre se compone del
/// interés aún no cobrado más el capital íntegro restante, lo que permite derivar ambos sin recorrer los pagos.
/// </summary>
public static class ImputacionFinanciera
{
    public const string EstadoPagoAprobado = "Aprobado";

    public static decimal SaldoCuota(Cuota cuota) => Math.Max(0, cuota.SaldoPendiente ?? cuota.Monto);

    public static decimal CapitalTotal(Cuota cuota) => Math.Max(0, cuota.Monto - Math.Max(0, cuota.Interes ?? 0));

    public static decimal CapitalPendiente(Cuota cuota) => Math.Min(SaldoCuota(cuota), CapitalTotal(cuota));

    public static decimal InteresPendiente(Cuota cuota) => Math.Max(0, SaldoCuota(cuota) - CapitalTotal(cuota));

    /// <summary>Divide un monto neto (ya descontada la mora) entre interés pendiente y capital.</summary>
    public static (decimal Interes, decimal Capital) ImputarInteresYCapital(Cuota cuota, decimal montoNeto)
    {
        var neto = Math.Max(0, montoNeto);
        var interes = Math.Min(neto, InteresPendiente(cuota));
        return (interes, neto - interes);
    }

    /// <summary>
    /// Punitorios ya cobrados por cuota (pagos aprobados). La mora pendiente es la devengada menos la cobrada:
    /// sin este ajuste cada pago parcial volvía a cobrar la mora completa desde el vencimiento.
    /// </summary>
    public static async Task<Dictionary<int, decimal>> ObtenerMoraCobradaAsync(this PrestaProContext context, IEnumerable<int> idsCuotas, CancellationToken cancellationToken = default)
    {
        var ids = idsCuotas.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<int, decimal>();

        var pagos = await context.Pagos
            .Where(p => ids.Contains(p.IdCuota) && p.Estado == EstadoPagoAprobado)
            .Select(p => new { p.IdCuota, p.MontoMora })
            .ToListAsync(cancellationToken);

        return pagos.GroupBy(p => p.IdCuota).ToDictionary(g => g.Key, g => g.Sum(p => p.MontoMora));
    }

    public static string Truncar(string? valor, int largoMaximo)
    {
        if (string.IsNullOrEmpty(valor)) return string.Empty;
        return valor.Length <= largoMaximo ? valor : valor[..largoMaximo];
    }
}
