using TuCredito.Controllers;
using TuCredito.Services.Implementations;
using Xunit;

namespace TuCredito.Tests;

public class CalculadoraServiceTests
{
    private readonly CalculadoraService _service = new();

    [Fact]
    public void CalcularSimulacion_SistemaFrances_GeneraCuotasCorrectas()
    {
        var entry = new SimulacionPrestamoEntryDTO
        {
            MontoPrestamo = 100000,
            CantidadCuotas = 12,
            InteresMensual = 5,
            IdSistAmortizacion = 2
        };

        var result = _service.CalcularSimulacion(entry);

        Assert.Equal(12, result.DetalleCuotas.Count);
        Assert.True(result.MontoCuota > 0);
        Assert.True(result.TotalAPagar > entry.MontoPrestamo);
        Assert.True(result.TasaEfectivaAnual > 0);
    }

    [Fact]
    public void CalcularSimulacion_SistemaAleman_CuotaDecreciente()
    {
        var entry = new SimulacionPrestamoEntryDTO
        {
            MontoPrestamo = 100000,
            CantidadCuotas = 12,
            InteresMensual = 5,
            IdSistAmortizacion = 3
        };

        var result = _service.CalcularSimulacion(entry);

        Assert.Equal(12, result.DetalleCuotas.Count);
        Assert.True(result.DetalleCuotas[0].Monto > result.DetalleCuotas[11].Monto);
    }

    [Fact]
    public void CalcularInteresMoratorio_PagoATiempo_DevuelveCero()
    {
        var vencimiento = new DateTime(2026, 1, 10);
        var pago = new DateTime(2026, 1, 10);

        Assert.Equal(0, _service.CalcularInteresMoratorio(10000, vencimiento, pago));
    }

    [Fact]
    public void CalcularInteresMoratorio_PagoTardio_DevuelveInteres()
    {
        var vencimiento = new DateTime(2026, 1, 10);
        var pago = new DateTime(2026, 1, 20);

        var interes = _service.CalcularInteresMoratorio(10000, vencimiento, pago);

        Assert.Equal(1000, interes); // 10000 * 1% * 10 días
    }

    [Fact]
    public void CalcularTasaEfectivaAnual_TasaMensualCero_DevuelveCero()
    {
        Assert.Equal(0, _service.CalcularTasaEfectivaAnual(0));
    }
}
