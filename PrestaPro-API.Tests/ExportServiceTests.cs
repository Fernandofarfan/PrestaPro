using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Implementations;
using Xunit;

namespace PrestaPro.Tests
{
    public class ExportServiceTests
    {
        private class MockCurrentUserService : ICurrentUserService
        {
            public int PrestamistaId => 1;
            public int TenantId => 1;
            public int EmpresaId => 1;
            public string Rol => "Admin";
            public string Sucursal => "Casa Central";
            public bool IsAdmin => true;
            public bool IsSupervisor => false;
            public bool IsCobrador => false;
            public bool IsCajero => false;
        }

        private PrestaProContext GetInMemoryContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<PrestaProContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .Options;
            return new PrestaProContext(options);
        }

        [Fact]
        public async Task ExportService_ExportPrestamosCsv_GeneratesValidCsvContent()
        {
            var db = GetInMemoryContext(Guid.NewGuid().ToString());
            var currentUser = new MockCurrentUserService();

            var prestatario = new Prestatario
            {
                Dni = 30111222,
                Nombre = "Carlos",
                Apellido = "Santana",
                Telefono = "1122334455",
                IdPrestamista = 1,
                EsActivo = true
            };
            db.Prestatarios.Add(prestatario);

            var prestamo = new Prestamo
            {
                IdPrestamo = 101,
                IdPrestamista = 1,
                DniPrestatario = 30111222,
                MontoOtorgado = 100000m,
                SaldoRestante = 80000m,
                CantidadCtas = 10,
                TasaInteres = 5m,
                FechaOtorgamiento = DateTime.Today,
                Fec1erVto = DateTime.Today.AddMonths(1),
                IdEstado = 1,
                IdSistAmortizacion = 1,
                Moneda = "ARS"
            };
            db.Prestamos.Add(prestamo);
            await db.SaveChangesAsync();

            var service = new ExportService(db, currentUser);
            var resultBytes = await service.ExportPrestamosCsvAsync();

            Assert.NotNull(resultBytes);
            Assert.NotEmpty(resultBytes);

            var csvString = Encoding.UTF8.GetString(resultBytes);
            Assert.Contains("ID Prestamo;DNI Cliente;Nombre Completo", csvString);
            Assert.Contains("Carlos Santana", csvString);
            Assert.Contains("100000.00;80000.00", csvString);
        }

        [Fact]
        public async Task ExportService_ExportCajaCsv_GeneratesValidCsvContent()
        {
            var db = GetInMemoryContext(Guid.NewGuid().ToString());
            var currentUser = new MockCurrentUserService();

            db.CajaMovimientos.Add(new CajaMovimiento
            {
                IdMovimiento = 50,
                IdPrestamista = 1,
                Fecha = DateTime.Today,
                Tipo = "Ingreso",
                Concepto = "Cobro Cuota #1",
                Monto = 15000m,
                MedioPago = "Efectivo",
                FechaCreacion = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var service = new ExportService(db, currentUser);
            var resultBytes = await service.ExportCajaCsvAsync();

            Assert.NotNull(resultBytes);
            Assert.NotEmpty(resultBytes);

            var csvString = Encoding.UTF8.GetString(resultBytes);
            Assert.Contains("ID Movimiento;Fecha;Tipo;Concepto;Monto;Medio de Pago", csvString);
            Assert.Contains("50;", csvString);
            Assert.Contains("Cobro Cuota #1", csvString);
            Assert.Contains("15000.00", csvString);
        }

        [Fact]
        public async Task ExportService_ExportPrestatariosAndAging_ReturnsAccurateReports()
        {
            var db = GetInMemoryContext(Guid.NewGuid().ToString());
            var currentUser = new MockCurrentUserService();

            var cliente = new Prestatario
            {
                Dni = 40555666,
                Nombre = "Elena",
                Apellido = "Gomez",
                Telefono = "1133445566",
                IdPrestamista = 1,
                EsActivo = true
            };
            db.Prestatarios.Add(cliente);

            var prestamo = new Prestamo
            {
                IdPrestamo = 202,
                IdPrestamista = 1,
                DniPrestatario = 40555666,
                MontoOtorgado = 50000m,
                SaldoRestante = 50000m,
                CantidadCtas = 2,
                TasaInteres = 10m,
                FechaOtorgamiento = DateTime.Today.AddMonths(-2),
                Fec1erVto = DateTime.Today.AddMonths(-1),
                IdEstado = 1,
                IdSistAmortizacion = 1,
                Moneda = "ARS"
            };
            db.Prestamos.Add(prestamo);

            var cuotaVencida = new Cuota
            {
                IdCuota = 301,
                IdPrestamo = 202,
                NroCuota = 1,
                FecVto = DateTime.Today.AddDays(-15),
                Monto = 25000m,
                SaldoPendiente = 25000m,
                IdEstado = 3 // Vencida
            };
            db.Cuotas.Add(cuotaVencida);
            await db.SaveChangesAsync();

            var service = new ExportService(db, currentUser);

            var borrowersCsv = await service.ExportPrestatariosCsvAsync();
            var borrowersStr = Encoding.UTF8.GetString(borrowersCsv);
            Assert.Contains("40555666;Elena;Gomez;1133445566", borrowersStr);

            var agingCsv = await service.ExportCarteraAgingCsvAsync();
            var agingStr = Encoding.UTF8.GetString(agingCsv);
            Assert.Contains("202;40555666;Elena Gomez", agingStr);
            Assert.Contains("1 a 30 dias", agingStr);
        }

        [Fact]
        public async Task ExportService_ExportarEstadoCuentaCliente_GeneratesConsolidatedReport()
        {
            var db = GetInMemoryContext(Guid.NewGuid().ToString());
            var currentUser = new MockCurrentUserService();

            var cliente = new Prestatario
            {
                Dni = 28999888,
                Nombre = "Roberto",
                Apellido = "Funes",
                Telefono = "1199887766",
                Domicilio = "Av. Santa Fe 1234",
                Correo = "roberto@funes.com",
                IdPrestamista = 1,
                EsActivo = true
            };
            db.Prestatarios.Add(cliente);

            var prestamo = new Prestamo
            {
                IdPrestamo = 505,
                IdPrestamista = 1,
                DniPrestatario = 28999888,
                MontoOtorgado = 200000m,
                SaldoRestante = 100000m,
                CantidadCtas = 2,
                TasaInteres = 10m,
                FechaOtorgamiento = DateTime.Today.AddMonths(-1),
                Fec1erVto = DateTime.Today,
                IdEstado = 1,
                IdSistAmortizacion = 1,
                Moneda = "ARS"
            };
            db.Prestamos.Add(prestamo);

            var cuota1 = new Cuota
            {
                IdCuota = 601,
                IdPrestamo = 505,
                NroCuota = 1,
                FecVto = DateTime.Today.AddMonths(-1),
                Monto = 100000m,
                SaldoPendiente = 0,
                IdEstado = 2 // Saldada
            };
            var cuota2 = new Cuota
            {
                IdCuota = 602,
                IdPrestamo = 505,
                NroCuota = 2,
                FecVto = DateTime.Today,
                Monto = 100000m,
                SaldoPendiente = 100000m,
                IdEstado = 1 // Pendiente
            };
            db.Cuotas.AddRange(cuota1, cuota2);

            var pago = new Pago
            {
                IdPago = 701,
                IdCuota = 601,
                IdMedioPago = 1,
                Monto = 100000m,
                MontoCapital = 90000m,
                MontoInteres = 10000m,
                MontoMora = 0m,
                FecPago = DateTime.Today.AddMonths(-1),
                Estado = "Aprobado",
                Saldo = 0m
            };
            db.Pagos.Add(pago);
            await db.SaveChangesAsync();

            var service = new ExportService(db, currentUser);
            var accountStatementBytes = await service.ExportarEstadoCuentaClienteAsync(28999888);

            Assert.NotNull(accountStatementBytes);
            Assert.NotEmpty(accountStatementBytes);

            var reportStr = Encoding.UTF8.GetString(accountStatementBytes);
            Assert.Contains("ESTADO DE CUENTA CONSOLIDADO", reportStr);
            Assert.Contains("Funes, Roberto", reportStr);
            Assert.Contains("28999888", reportStr);
            Assert.Contains("505", reportStr);
            Assert.Contains("Total Capital Otorgado: $200000.00", reportStr);
        }
    }
}
