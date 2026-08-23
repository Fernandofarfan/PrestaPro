using System;
using PrestaPro.Controllers;
using PrestaPro.DTOs;
using PrestaPro.Services.Implementations;
using Xunit;

namespace PrestaPro.Tests;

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
            IdSistAmortizacion = 1 // Francés
        };

        var result = _service.CalcularSimulacion(entry);

        Assert.Equal(12, result.DetalleCuotas.Count);
        Assert.True(result.MontoCuota > 0);
        Assert.True(result.TotalAPagar > entry.MontoPrestamo);
        Assert.True(result.TasaEfectivaAnual > 0);
        // En sistema Francés, la cuota es constante
        Assert.Equal(result.DetalleCuotas[0].Monto, result.DetalleCuotas[1].Monto);
    }

    [Fact]
    public void CalcularSimulacion_SistemaAleman_CuotaDecreciente()
    {
        var entry = new SimulacionPrestamoEntryDTO
        {
            MontoPrestamo = 100000,
            CantidadCuotas = 12,
            InteresMensual = 5,
            IdSistAmortizacion = 2 // Alemán
        };

        var result = _service.CalcularSimulacion(entry);

        Assert.Equal(12, result.DetalleCuotas.Count);
        // En sistema Alemán, la primera cuota es mayor que la última
        Assert.True(result.DetalleCuotas[0].Monto > result.DetalleCuotas[11].Monto);
        // La amortización de capital es constante
        Assert.Equal(result.DetalleCuotas[0].Capital, result.DetalleCuotas[1].Capital);
    }

    [Fact]
    public void CalcularSimulacion_SistemaAmericano_SoloInteresesYCapitalAlFinal()
    {
        var entry = new SimulacionPrestamoEntryDTO
        {
            MontoPrestamo = 100000,
            CantidadCuotas = 6,
            InteresMensual = 5,
            IdSistAmortizacion = 3 // Americano
        };

        var result = _service.CalcularSimulacion(entry);

        Assert.Equal(6, result.DetalleCuotas.Count);
        // Las primeras cuotas pagan 0 de capital
        Assert.Equal(0, result.DetalleCuotas[0].Capital);
        Assert.Equal(5000, result.DetalleCuotas[0].Interes);
        // La última cuota amortiza el total del capital
        Assert.Equal(100000, result.DetalleCuotas[5].Capital);
    }

    [Fact]
    public void CalcularSimulacion_SistemaDirecto_TasaFija()
    {
        var entry = new SimulacionPrestamoEntryDTO
        {
            MontoPrestamo = 100000,
            CantidadCuotas = 5,
            InteresMensual = 10,
            IdSistAmortizacion = 4 // Directo / Tasa Fija
        };

        var result = _service.CalcularSimulacion(entry);

        Assert.Equal(5, result.DetalleCuotas.Count);
        Assert.Equal(150000, result.TotalAPagar);
        Assert.Equal(30000, result.MontoCuota);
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

        var interes = _service.CalcularInteresMoratorio(10000, vencimiento, pago, tasaDiaria: 1.0m, diasGracia: 0);

        Assert.Equal(1000, interes); // 10000 * 1% * 10 días
    }

    [Fact]
    public void CalcularInteresMoratorio_ConDiasGracia_DescuentaGraciaCorrectamente()
    {
        var vencimiento = new DateTime(2026, 1, 10);
        var pago = new DateTime(2026, 1, 20); // 10 días de atraso

        // Con 5 días de gracia, solo cobra mora por 5 días (10 - 5 = 5)
        var interes = _service.CalcularInteresMoratorio(10000, vencimiento, pago, tasaDiaria: 1.0m, diasGracia: 5);

        Assert.Equal(500, interes); // 10000 * 1% * 5 días
    }

    [Fact]
    public void CalcularInteresMoratorio_DentroDeDiasGracia_DevuelveCero()
    {
        var vencimiento = new DateTime(2026, 1, 10);
        var pago = new DateTime(2026, 1, 13); // 3 días de atraso

        // Con 5 días de gracia, no cobra nada
        var interes = _service.CalcularInteresMoratorio(10000, vencimiento, pago, tasaDiaria: 1.0m, diasGracia: 5);

        Assert.Equal(0, interes);
    }

    [Fact]
    public void CalcularTasaEfectivaAnual_TasaMensualCero_DevuelveCero()
    {
        Assert.Equal(0, _service.CalcularTasaEfectivaAnual(0));
    }
}
