using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Implementations;
using Xunit;

namespace PrestaPro.Tests;

public class AnalyticsAndWebhooksTests
{
    private PrestaProContext GetInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<PrestaProContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new PrestaProContext(options);
    }

    [Fact]
    public async Task AnalyticsService_GetCashflowForecast_CalculatesAccurateTotals()
    {
        var db = GetInMemoryContext("TestCashflowDb");

        var prestamo = new Prestamo
        {
            IdPrestamo = 1,
            IdPrestamista = 10,
            DniPrestatario = 12345678,
            MontoOtorgado = 60000,
            SaldoRestante = 60000,
            CantidadCtas = 3,
            IdEstado = 1, // Activo
            FechaOtorgamiento = DateTime.Today,
            Fec1erVto = DateTime.Today.AddDays(10),
            TasaInteres = 10
        };
        db.Prestamos.Add(prestamo);

        var c1 = new Cuota { IdCuota = 11, IdPrestamo = 1, NroCuota = 1, Monto = 20000, SaldoPendiente = 20000, IdEstado = 1, FecVto = DateTime.Today.AddDays(10) };
        var c2 = new Cuota { IdCuota = 12, IdPrestamo = 1, NroCuota = 2, Monto = 20000, SaldoPendiente = 20000, IdEstado = 1, FecVto = DateTime.Today.AddDays(40) };
        var c3 = new Cuota { IdCuota = 13, IdPrestamo = 1, NroCuota = 3, Monto = 20000, SaldoPendiente = 20000, IdEstado = 1, FecVto = DateTime.Today.AddDays(70) };
        db.Cuotas.AddRange(c1, c2, c3);

        db.CajaMovimientos.Add(new CajaMovimiento
        {
            IdPrestamista = 10,
            Tipo = "Ingreso",
            Monto = 150000,
            Concepto = "Aporte Inicial"
        });

        await db.SaveChangesAsync();

        var service = new AnalyticsService(db);
        var forecast = await service.GetCashflowForecastAsync(10);

        Assert.NotNull(forecast);
        Assert.Equal(20000, forecast.TotalCobranzasProyectadas30Dias);
        Assert.Equal(40000, forecast.TotalCobranzasProyectadas60Dias);
        Assert.Equal(60000, forecast.TotalCobranzasProyectadas90Dias);
        Assert.Equal(150000, forecast.SaldoCajaDisponibleActual);
        Assert.NotEmpty(forecast.Periodos);
    }

    [Fact]
    public async Task NotificationDispatcherService_GeneratesCorrectPreviewAndSends()
    {
        var db = GetInMemoryContext("TestNotificationDb");

        var prestatario = new Prestatario
        {
            Dni = 99887766,
            IdPrestamista = 1,
            Nombre = "Sofia",
            Apellido = "Romero",
            Telefono = "1133445566",
            EsActivo = true
        };
        db.Prestatarios.Add(prestatario);

        var prestamo = new Prestamo
        {
            IdPrestamo = 20,
            IdPrestamista = 1,
            DniPrestatario = 99887766,
            MontoOtorgado = 30000,
            SaldoRestante = 30000,
            IdEstado = 1
        };
        db.Prestamos.Add(prestamo);

        var cuota = new Cuota
        {
            IdCuota = 201,
            IdPrestamo = 20,
            NroCuota = 1,
            Monto = 15000,
            SaldoPendiente = 15000,
            IdEstado = 1,
            FecVto = DateTime.Today
        };
        db.Cuotas.Add(cuota);
        await db.SaveChangesAsync();

        var service = new NotificationDispatcherService(db);

        var preview = await service.GetTemplatePreviewAsync(1, 99887766, "VencimientoHoy", 201);
        Assert.NotNull(preview);
        Assert.Contains("Sofia Romero", preview.ContenidoGenerado);
        Assert.True(preview.ContenidoGenerado.Contains("15.000") || preview.ContenidoGenerado.Contains("15,000") || preview.ContenidoGenerado.Contains("15000"));
        Assert.Contains("wa.me/5491133445566", preview.UrlWhatsApp);

        var sendResult = await service.SendNotificationAsync(1, new SendNotificationRequestDto
        {
            Dni = 99887766,
            IdCuota = 201,
            TipoPlantilla = "VencimientoHoy",
            Canal = "WhatsApp"
        });

        Assert.NotNull(sendResult);
        Assert.Equal("Enviado", sendResult.Estado);

        var summary = await service.GetNotificationSummaryAsync(1);
        Assert.NotNull(summary);
        Assert.True(summary.RecordatoriosHoyPendientes >= 1);
    }

    [Fact]
    public async Task PagoOnlineService_ProcesarPagoOnline_UpdatesCuotaAndCreatesCajaEntry()
    {
        var db = GetInMemoryContext("TestPagoOnlineDb");

        var medio = new MediosDePago { IdMedioPago = 2, Descripcion = "Transferencia", Moneda = "ARS" };
        db.MediosDePagos.Add(medio);

        var prestamo = new Prestamo
        {
            IdPrestamo = 30,
            IdPrestamista = 5,
            DniPrestatario = 11223344,
            MontoOtorgado = 20000,
            SaldoRestante = 20000,
            IdEstado = 1
        };
        db.Prestamos.Add(prestamo);

        var cuota = new Cuota
        {
            IdCuota = 301,
            IdPrestamo = 30,
            IdPrestamoNavigation = prestamo,
            NroCuota = 1,
            Monto = 10000,
            SaldoPendiente = 10000,
            IdEstado = 1,
            FecVto = DateTime.Today
        };
        prestamo.Cuota.Add(cuota);
        db.Cuotas.Add(cuota);
        await db.SaveChangesAsync();

        var service = new PagoOnlineService(db);

        // Generar Cobro Online
        var cobroOnline = await service.GenerarCobroOnlineAsync(5, new GenerarCobroOnlineRequestDto
        {
            IdCuota = 301,
            Monto = 10000
        });

        Assert.NotNull(cobroOnline);
        Assert.NotEmpty(cobroOnline.ExternalReference);
        Assert.NotEmpty(cobroOnline.QrCodeContent);

        // Procesar Pago
        var result = await service.ProcesarPagoOnlineAsync(301, 10000, "MercadoPago", cobroOnline.ExternalReference);

        Assert.True(result.Exitoso);
        Assert.Equal(10000, result.MontoCobrado);
        Assert.Equal("Saldada", result.EstadoCuotaResultante);

        // Verificar cuota y caja
        var cuotaDb = await db.Cuotas.FindAsync(301);
        Assert.NotNull(cuotaDb);
        Assert.Equal(2, cuotaDb.IdEstado);
        Assert.Equal(0, cuotaDb.SaldoPendiente);

        var cajaMov = await db.CajaMovimientos.FirstOrDefaultAsync(m => m.IdPrestamo == 30);
        Assert.NotNull(cajaMov);
        Assert.Equal("Ingreso", cajaMov.Tipo);
        Assert.Equal(10000, cajaMov.Monto);
        Assert.Equal("MercadoPago", cajaMov.MedioPago);
    }
}
