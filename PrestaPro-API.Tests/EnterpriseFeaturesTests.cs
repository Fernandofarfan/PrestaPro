#nullable enable
using System;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Moq;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Profiles;
using PrestaPro.Security;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Interfaces;
using Xunit;

namespace PrestaPro.Tests;

public class EnterpriseFeaturesTests
{
    private PrestaProContext GetInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<PrestaProContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new PrestaProContext(options);
    }

    private IMapper GetMapper()
    {
        var mock = new Mock<IMapper>();
        return mock.Object;
    }

    [Fact]
    public async Task Pago_CascadeImputation_AllocatesMoraInterestAndCapitalCorrectly()
    {
        using var db = GetInMemoryContext("TestCascadeImputation");
        var mockUser = new Mock<ICurrentUserService>();
        mockUser.Setup(u => u.PrestamistaId).Returns(1);
        mockUser.Setup(u => u.EmpresaId).Returns(1);
        mockUser.Setup(u => u.TenantId).Returns(1);

        var prestamista = new Prestamista
        {
            Id = 1,
            Nombre = "Financiera",
            Apellido = "S.A.",
            Usuario = "admin",
            ContraseniaHash = "hash",
            TasaMoraDiaria = 1.0m,
            DiasGracia = 0
        };

        var prestatario = new Prestatario
        {
            Dni = 33445566,
            Nombre = "Martin",
            Apellido = "Gomez",
            IdPrestamista = 1
        };

        var prestamo = new Prestamo
        {
            IdPrestamo = 101,
            IdPrestamista = 1,
            DniPrestatario = 33445566,
            MontoOtorgado = 50000,
            SaldoRestante = 50000,
            CantidadCtas = 1,
            IdEstado = 1,
            FechaOtorgamiento = DateTime.Today.AddDays(-30)
        };

        var cuota = new Cuota
        {
            IdCuota = 201,
            IdPrestamo = 101,
            NroCuota = 1,
            Monto = 10000,
            Interes = 2000, // 2000 interés, 8000 capital
            SaldoPendiente = 10000,
            FecVto = DateTime.Today.AddDays(-10), // Vencida hace 10 días -> Mora = 10000 * 1% * 10 = 1000
            IdEstado = 3 // Vencida
        };

        db.Prestamistas.Add(prestamista);
        db.Prestatarios.Add(prestatario);
        db.Prestamos.Add(prestamo);
        db.Cuotas.Add(cuota);
        db.MediosDePagos.Add(new MediosDePago { IdMedioPago = 1, Descripcion = "Efectivo", Moneda = "ARS" });
        await db.SaveChangesAsync();

        var service = new PagoService(db, GetMapper(), mockUser.Object, new CalculadoraService());

        // Pago parcial de $2500:
        // 1° Mora calculada ($1000) -> $1000
        // 2° Interés ($2000) -> toma el resto ($1500)
        // 3° Capital -> $0
        var pago = new Pago
        {
            IdCuota = 201,
            Monto = 2500,
            FecPago = DateTime.Today,
            IdMedioPago = 1
        };

        var result = await service.NewPago(pago);
        Assert.True(result);

        var pagoGuardado = await db.Pagos.FirstOrDefaultAsync(p => p.IdCuota == 201);
        Assert.NotNull(pagoGuardado);
        Assert.Equal(1000, pagoGuardado.MontoMora);
        Assert.Equal(1500, pagoGuardado.MontoInteres);
        Assert.Equal(0, pagoGuardado.MontoCapital);
        Assert.Equal(1, pagoGuardado.IdUsuarioCobrador);
    }

    [Fact]
    public async Task CierreCaja_CalculatesDifferenceAndLocksFurtherTransactions()
    {
        using var db = GetInMemoryContext("TestCierreCajaLock");
        var mockUser = new Mock<ICurrentUserService>();
        mockUser.Setup(u => u.PrestamistaId).Returns(1);
        mockUser.Setup(u => u.EmpresaId).Returns(1);
        mockUser.Setup(u => u.TenantId).Returns(1);

        var prestamista = new Prestamista
        {
            Id = 1,
            Nombre = "Financiera",
            Apellido = "S.A.",
            Usuario = "admin",
            ContraseniaHash = "h"
        };
        db.Prestamistas.Add(prestamista);

        // Movimientos de efectivo: Ingreso $15000, Egreso $5000 -> Saldo Teórico = $10000
        db.CajaMovimientos.Add(new CajaMovimiento
        {
            IdPrestamista = 1,
            Fecha = DateTime.Today,
            Tipo = "Ingreso",
            Concepto = "Cobro cuota",
            Monto = 15000,
            MedioPago = "Efectivo"
        });
        db.CajaMovimientos.Add(new CajaMovimiento
        {
            IdPrestamista = 1,
            Fecha = DateTime.Today,
            Tipo = "Egreso",
            Concepto = "Desembolso crédito",
            Monto = 5000,
            MedioPago = "Efectivo"
        });
        await db.SaveChangesAsync();

        var mapper = GetMapper();
        var cajaService = new CajaService(db, mapper, mockUser.Object);

        // Cajero declara $9800 en efectivo físico contado (Faltante de $200)
        var cierre = await cajaService.EjecutarCierreCajaAsync(new CierreCajaRequestDTO
        {
            SaldoFisicoDeclarado = 9800,
            FechaCierre = DateTime.Today,
            Observaciones = "Cierre de turno tarde"
        });

        Assert.NotNull(cierre);
        Assert.Equal(10000, cierre.SaldoTeoricoSistema);
        Assert.Equal(9800, cierre.SaldoFisicoDeclarado);
        Assert.Equal(-200, cierre.Diferencia);
        Assert.Equal("Cerrado", cierre.Estado);

        // Intentar registrar un movimiento en la fecha cerrada debe arrojar InvalidOperationException
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await cajaService.RegistrarMovimientoManualAsync(new NuevoMovimientoCajaDTO
            {
                Tipo = "Ingreso",
                Concepto = "Aporte tardío",
                Monto = 1000,
                MedioPago = "Efectivo"
            });
        });
    }

    [Fact]
    public async Task PostPrestamo_ThrowsInvalidOperationException_WhenPlanLimitExceeded()
    {
        using var db = GetInMemoryContext("TestPlanLimits");
        var mockUser = new Mock<ICurrentUserService>();
        mockUser.Setup(u => u.PrestamistaId).Returns(1);
        mockUser.Setup(u => u.EmpresaId).Returns(1);
        mockUser.Setup(u => u.TenantId).Returns(1);

        var prestamista = new Prestamista
        {
            Id = 1,
            Nombre = "Financiera",
            Apellido = "S.A.",
            Usuario = "admin",
            ContraseniaHash = "h",
            PlanSuscripcion = "Starter" // Límite: 50 créditos
        };
        db.Prestamistas.Add(prestamista);

        db.Prestatarios.Add(new Prestatario
        {
            Dni = 12345678,
            Nombre = "Juan",
            Apellido = "Perez",
            IdPrestamista = 1
        });

        // Insertar 50 préstamos activos ya existentes
        for (int i = 1; i <= 50; i++)
        {
            db.Prestamos.Add(new Prestamo
            {
                IdPrestamo = i,
                IdPrestamista = 1,
                DniPrestatario = 12345678,
                MontoOtorgado = 10000,
                SaldoRestante = 10000,
                CantidadCtas = 1,
                IdEstado = 1, // Activo
                FechaOtorgamiento = DateTime.Today
            });
        }
        await db.SaveChangesAsync();

        var mockMapper = new Mock<IMapper>();
        mockMapper.Setup(m => m.Map<Prestamo>(It.IsAny<PrestamoDTO>())).Returns((PrestamoDTO dto) => new Prestamo
        {
            DniPrestatario = dto.DniPrestatario,
            MontoOtorgado = dto.MontoOtorgado,
            CantidadCtas = dto.CantidadCtas,
            TasaInteres = dto.TasaInteres,
            IdSistAmortizacion = dto.IdSistAmortizacion,
            FrecuenciaPago = dto.FrecuenciaPago,
            IdEstado = dto.IdEstado,
            FechaOtorgamiento = dto.FechaOtorgamiento,
            Fec1erVto = dto.Fec1erVto
        });

        var mockPrestamistaService = new Mock<IPrestamistaService>();
        mockPrestamistaService.Setup(s => s.ObtenerIdUsuarioLogueado(default)).ReturnsAsync(1);

        var service = new PrestamoService(db, mockMapper.Object, new CalculadoraService(), mockPrestamistaService.Object, mockUser.Object);

        // El crédito número 51 debe ser rechazado por límite de plan
        var nuevoCredito = new PrestamoDTO
        {
            DniPrestatario = 12345678,
            NombrePrestatario = "Juan Perez",
            MontoOtorgado = 15000,
            CantidadCtas = 3,
            TasaInteres = 5,
            IdSistAmortizacion = 1,
            FrecuenciaPago = 1,
            IdEstado = 1,
            FechaOtorgamiento = DateTime.Today,
            Fec1erVto = DateTime.Today.AddMonths(1)
        };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await service.PostPrestamo(nuevoCredito);
        });

        Assert.Contains("límite máximo de 50 créditos", ex.Message);
    }
}

