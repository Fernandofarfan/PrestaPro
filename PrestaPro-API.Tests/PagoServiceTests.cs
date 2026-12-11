using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Moq;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Interfaces;
using Xunit;

namespace PrestaPro.Tests
{
    public class PagoServiceTests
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
        public async Task NewPago_RegistersPayment_UpdatesBalances_AndAddsCajaMovimiento()
        {
            var db = GetInMemoryContext("TestNewPagoDb");
            var mockUser = new Mock<ICurrentUserService>();
            mockUser.Setup(u => u.PrestamistaId).Returns(1);
            mockUser.Setup(u => u.TenantId).Returns(1);

            var prestamista = new Prestamista { Id = 1, Nombre = "Juan", Apellido = "Prestamista", Usuario = "juan", ContraseniaHash = "h" };
            var prestatario = new Prestatario { Dni = 12345678, Nombre = "Ana", Apellido = "Lopez", IdPrestamista = 1, EsActivo = true };
            var prestamo = new Prestamo
            {
                IdPrestamo = 1,
                IdPrestamista = 1,
                DniPrestatario = 12345678,
                MontoOtorgado = 10000,
                SaldoRestante = 10000,
                CantidadCtas = 1,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today
            };
            var cuota = new Cuota
            {
                IdCuota = 1,
                IdPrestamo = 1,
                NroCuota = 1,
                Monto = 10000,
                SaldoPendiente = 10000,
                IdEstado = 1,
                FecVto = DateTime.Today.AddDays(10)
            };
            var medio = new MediosDePago { IdMedioPago = 1, Descripcion = "Efectivo", Moneda = "ARS" };

            db.Prestamistas.Add(prestamista);
            db.Prestatarios.Add(prestatario);
            db.Prestamos.Add(prestamo);
            db.Cuotas.Add(cuota);
            db.MediosDePagos.Add(medio);
            await db.SaveChangesAsync();

            var service = new PagoService(db, GetMapper(), mockUser.Object, new CalculadoraService());

            var pago = new Pago
            {
                IdCuota = 1,
                Monto = 10000,
                FecPago = DateTime.Today,
                IdMedioPago = 1
            };

            var ok = await service.NewPago(pago);
            Assert.True(ok);

            var updatedCuota = await db.Cuotas.FindAsync(1);
            Assert.Equal(0, updatedCuota!.SaldoPendiente);
            Assert.Equal(2, updatedCuota.IdEstado); // Saldada

            var updatedPrestamo = await db.Prestamos.FindAsync(1);
            Assert.Equal(0, updatedPrestamo!.SaldoRestante);
            Assert.Equal(2, updatedPrestamo.IdEstado); // Finalizado

            var cajaMov = await db.CajaMovimientos.FirstOrDefaultAsync(c => c.IdPrestamo == 1);
            Assert.NotNull(cajaMov);
            Assert.Equal("Ingreso", cajaMov.Tipo);
            Assert.Equal(10000, cajaMov.Monto);
        }

        [Fact]
        public async Task AnularPago_RestoresBalances_ReactivatesPrestamo_AndAddsCompensatingCajaMovimiento()
        {
            var db = GetInMemoryContext("TestAnularPagoDb");
            var mockUser = new Mock<ICurrentUserService>();
            mockUser.Setup(u => u.PrestamistaId).Returns(1);
            mockUser.Setup(u => u.TenantId).Returns(1);

            var prestamista = new Prestamista { Id = 1, Nombre = "Juan", Apellido = "Prestamista", Usuario = "juan", ContraseniaHash = "h" };
            var prestatario = new Prestatario { Dni = 12345678, Nombre = "Ana", Apellido = "Lopez", IdPrestamista = 1, EsActivo = true };
            var prestamo = new Prestamo
            {
                IdPrestamo = 2,
                IdPrestamista = 1,
                DniPrestatario = 12345678,
                MontoOtorgado = 10000,
                SaldoRestante = 0,
                CantidadCtas = 1,
                IdEstado = 2, // Finalizado
                FechaOtorgamiento = DateTime.Today.AddDays(-30)
            };
            var cuota = new Cuota
            {
                IdCuota = 2,
                IdPrestamo = 2,
                NroCuota = 1,
                Monto = 10000,
                SaldoPendiente = 0,
                IdEstado = 2, // Saldada
                FecVto = DateTime.Today.AddDays(5)
            };
            var medio = new MediosDePago { IdMedioPago = 1, Descripcion = "Efectivo", Moneda = "ARS" };
            var pago = new Pago
            {
                IdPago = 50,
                IdCuota = 2,
                Monto = 10000,
                FecPago = DateTime.Today,
                IdMedioPago = 1,
                Estado = "Aprobado",
                Saldo = 0
            };

            db.Prestamistas.Add(prestamista);
            db.Prestatarios.Add(prestatario);
            db.Prestamos.Add(prestamo);
            db.Cuotas.Add(cuota);
            db.MediosDePagos.Add(medio);
            db.Pagos.Add(pago);
            await db.SaveChangesAsync();

            var service = new PagoService(db, GetMapper(), mockUser.Object, new CalculadoraService());

            var ok = await service.AnularPagoAsync(50, "Error en carga de comprobante");
            Assert.True(ok);

            var updatedPago = await db.Pagos.FindAsync(50);
            Assert.Equal("Anulado", updatedPago!.Estado);
            Assert.Contains("[ANULADO]", updatedPago.Observaciones);

            var updatedCuota = await db.Cuotas.FindAsync(2);
            Assert.Equal(10000, updatedCuota!.SaldoPendiente);
            Assert.Equal(1, updatedCuota.IdEstado); // Pendiente

            var updatedPrestamo = await db.Prestamos.FindAsync(2);
            Assert.Equal(10000, updatedPrestamo!.SaldoRestante);
            Assert.Equal(1, updatedPrestamo.IdEstado); // Reactivado a Activo

            var egresoCaja = await db.CajaMovimientos.FirstOrDefaultAsync(c => c.IdPago == 50 && c.Tipo == "Egreso");
            Assert.NotNull(egresoCaja);
            Assert.Equal(10000, egresoCaja.Monto);
            Assert.Contains("Anulación", egresoCaja.Concepto);
        }

        [Fact]
        public async Task PortalService_PhoneMismatch_ThrowsUnauthorizedAccessException()
        {
            var db = GetInMemoryContext("TestPortalPhoneValidationDb");
            var prestatario = new Prestatario
            {
                Dni = 99887766,
                Nombre = "Carlos",
                Apellido = "Test",
                Telefono = "1133445566",
                IdPrestamista = 1,
                EsActivo = true
            };
            db.Prestatarios.Add(prestatario);
            await db.SaveChangesAsync();

            var portalService = new PortalService(db);

            // Mismatched phone should throw
            await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            {
                await portalService.GetBorrowerAccountSummary(99887766, "1199999999");
            });

            // Correct phone should succeed
            var result = await portalService.GetBorrowerAccountSummary(99887766, "1133445566");
            Assert.NotNull(result);
            Assert.Equal("Carlos", result.Nombre);
        }

        [Fact]
        public async Task NotificationDispatcher_SendNotification_PersistsToDb()
        {
            var db = GetInMemoryContext("TestNotificationsDb");
            var prestamista = new Prestamista { Id = 1, Nombre = "Admin", Apellido = "Lender", Usuario = "admin", ContraseniaHash = "h" };
            var prestatario = new Prestatario { Dni = 44556677, Nombre = "Sofia", Apellido = "Diaz", Telefono = "5491122334455", IdPrestamista = 1, EsActivo = true };
            db.Prestamistas.Add(prestamista);
            db.Prestatarios.Add(prestatario);
            await db.SaveChangesAsync();

            var service = new NotificationDispatcherService(db);

            var req = new SendNotificationRequestDto
            {
                Dni = 44556677,
                Canal = "WhatsApp",
                TipoPlantilla = "VencimientoHoy"
            };

            var item = await service.SendNotificationAsync(1, req);
            Assert.NotNull(item);
            Assert.Equal("Sofia Diaz", item.NombrePrestatario);

            var savedLog = await db.NotificacionLogs.FirstOrDefaultAsync(n => n.Dni == 44556677);
            Assert.NotNull(savedLog);
            Assert.Equal("WhatsApp", savedLog.Canal);
            Assert.Equal("Enviado", savedLog.Estado);

            var summary = await service.GetNotificationSummaryAsync(1);
            Assert.True(summary.TotalNotificacionesEnviadasMes >= 1);
        }

        [Fact]
        public async Task RegistrarPagoCascada_MultipleInstallments_CancelsFirstAndPartiallyPaysSecond()
        {
            var db = GetInMemoryContext("TestPagoCascadaDb");
            var mockUser = new Mock<ICurrentUserService>();
            mockUser.Setup(u => u.PrestamistaId).Returns(1);
            mockUser.Setup(u => u.TenantId).Returns(1);

            var prestamista = new Prestamista { Id = 1, Nombre = "Juan", Apellido = "Prestamista", Usuario = "juan", ContraseniaHash = "h", TasaMoraDiaria = 1.0m, DiasGracia = 0 };
            var prestatario = new Prestatario { Dni = 22334455, Nombre = "Marcos", Apellido = "Perez", IdPrestamista = 1, EsActivo = true };
            var prestamo = new Prestamo
            {
                IdPrestamo = 10,
                IdPrestamista = 1,
                DniPrestatario = 22334455,
                MontoOtorgado = 20000,
                SaldoRestante = 20000,
                CantidadCtas = 2,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today.AddMonths(-2)
            };
            var cuota1 = new Cuota
            {
                IdCuota = 101,
                IdPrestamo = 10,
                NroCuota = 1,
                Monto = 10000,
                Interes = 2000,
                SaldoPendiente = 10000,
                IdEstado = 1,
                FecVto = DateTime.Today.AddMonths(-1)
            };
            var cuota2 = new Cuota
            {
                IdCuota = 102,
                IdPrestamo = 10,
                NroCuota = 2,
                Monto = 10000,
                Interes = 2000,
                SaldoPendiente = 10000,
                IdEstado = 1,
                FecVto = DateTime.Today.AddDays(15)
            };
            var medio = new MediosDePago { IdMedioPago = 1, Descripcion = "Efectivo", Moneda = "ARS" };

            db.Prestamistas.Add(prestamista);
            db.Prestatarios.Add(prestatario);
            db.Prestamos.Add(prestamo);
            db.Cuotas.AddRange(cuota1, cuota2);
            db.MediosDePagos.Add(medio);
            await db.SaveChangesAsync();

            var service = new PagoService(db, GetMapper(), mockUser.Object, new CalculadoraService());

            // Paga $15.000: debe cancelar cuota 1 ($10.000 + mora) y el resto amortizar cuota 2
            var resp = await service.RegistrarPagoCascadaAsync(new PagoCascadaRequestDTO
            {
                IdPrestamo = 10,
                MontoTotal = 15000,
                IdMedioPago = 1,
                FechaPago = DateTime.Today
            });

            Assert.NotNull(resp);
            Assert.True(resp.CuotasCanceladasCount >= 1);
            Assert.Equal(15000, resp.MontoTotalAbonado);

            var c1Updated = await db.Cuotas.FindAsync(101);
            Assert.Equal(0, c1Updated?.SaldoPendiente);
            Assert.Equal(2, c1Updated?.IdEstado); // Saldada

            var c2Updated = await db.Cuotas.FindAsync(102);
            Assert.True(c2Updated?.SaldoPendiente < 10000);

            var pUpdated = await db.Prestamos.FindAsync(10);
            Assert.True(pUpdated?.SaldoRestante < 20000);
        }

        [Fact]
        public async Task GetRendicionCobradores_ReturnsGroupedCollectorIntake()
        {
            var db = GetInMemoryContext("TestRendicionCobradoresDb");
            var mockUser = new Mock<ICurrentUserService>();
            mockUser.Setup(u => u.PrestamistaId).Returns(1);
            mockUser.Setup(u => u.TenantId).Returns(1);

            var prestamista = new Prestamista { Id = 1, EmpresaId = 1, Nombre = "Admin", Apellido = "Principal", Usuario = "admin", Rol = "Admin", ContraseniaHash = "h" };
            var cobrador1 = new Prestamista { Id = 2, EmpresaId = 1, Nombre = "Carlos", Apellido = "Cobrador", Usuario = "carlos", Rol = "Cobrador", Sucursal = "Norte", ContraseniaHash = "h", EsActivo = true };
            var prestatario = new Prestatario { Dni = 33445566, Nombre = "Valeria", Apellido = "Gomez", IdPrestamista = 1, EsActivo = true };
            var prestamo = new Prestamo { IdPrestamo = 20, IdPrestamista = 1, DniPrestatario = 33445566, MontoOtorgado = 10000, SaldoRestante = 10000, CantidadCtas = 1, IdEstado = 1, FechaOtorgamiento = DateTime.Today };
            var cuota = new Cuota { IdCuota = 201, IdPrestamo = 20, NroCuota = 1, Monto = 5000, SaldoPendiente = 5000, IdEstado = 1, FecVto = DateTime.Today };
            var medioEfectivo = new MediosDePago { IdMedioPago = 1, Descripcion = "Efectivo", Moneda = "ARS" };

            var pago = new Pago
            {
                IdPago = 1,
                IdCuota = 201,
                Monto = 5000,
                FecPago = DateTime.Today,
                IdMedioPago = 1,
                IdUsuarioCobrador = 2,
                Estado = "Aprobado"
            };

            db.Prestamistas.AddRange(prestamista, cobrador1);
            db.Prestatarios.Add(prestatario);
            db.Prestamos.Add(prestamo);
            db.Cuotas.Add(cuota);
            db.MediosDePagos.Add(medioEfectivo);
            db.Pagos.Add(pago);
            await db.SaveChangesAsync();

            var cajaService = new CajaService(db, GetMapper(), mockUser.Object);

            var resumen = await cajaService.GetRendicionCobradoresAsync(DateTime.Today);
            Assert.NotNull(resumen);
            Assert.Equal(5000, resumen.TotalRecaudadoEquipo);
            Assert.Equal(1, resumen.TotalOperacionesEquipo);

            var rendicionCarlos = resumen.Rendiciones.Find(r => r.IdCobrador == 2);
            Assert.NotNull(rendicionCarlos);
            Assert.Equal(5000, rendicionCarlos.TotalCobrado);
            Assert.Equal(5000, rendicionCarlos.TotalEfectivo);
            Assert.Equal("Carlos Cobrador", rendicionCarlos.NombreCobrador);
        }
    }
}

