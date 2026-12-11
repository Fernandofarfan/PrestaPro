using System;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using PrestaPro.Data;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Interfaces;
using Xunit;

namespace PrestaPro.Tests
{
    public class FinancialEngineTests
    {
        private const int IdPrestamo = 1;
        private const int DniCliente = 20111222;

        private static PrestaProContext CrearContexto() =>
            new(new DbContextOptionsBuilder<PrestaProContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);

        private static async Task SembrarPrestamoAsync(PrestaProContext db, params (decimal Monto, decimal Interes, decimal Saldo, int DiasHastaVencimiento)[] cuotas)
        {
            db.Prestamistas.Add(new Prestamista { Id = 1, Nombre = "Fin", Apellido = "Ciera", Usuario = "fin", ContraseniaHash = "h", EmpresaId = 1, TasaMoraDiaria = 1.0m, DiasGracia = 0 });
            db.Prestatarios.Add(new Prestatario { Dni = DniCliente, Nombre = "Luis", Apellido = "Sosa", IdPrestamista = 1, EsActivo = true });
            db.Prestamos.Add(new Prestamo
            {
                IdPrestamo = IdPrestamo,
                IdPrestamista = 1,
                DniPrestatario = DniCliente,
                MontoOtorgado = cuotas.Sum(c => c.Monto - c.Interes),
                SaldoRestante = cuotas.Sum(c => c.Saldo),
                CantidadCtas = cuotas.Length,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today.AddMonths(-1),
                Fec1erVto = DateTime.Today.AddDays(cuotas.Min(c => c.DiasHastaVencimiento)),
                IdSistAmortizacion = 1,
                TasaInteres = 10,
                Moneda = "ARS"
            });

            for (var i = 0; i < cuotas.Length; i++)
            {
                var c = cuotas[i];
                db.Cuotas.Add(new Cuota
                {
                    IdCuota = i + 1,
                    IdPrestamo = IdPrestamo,
                    NroCuota = i + 1,
                    Monto = c.Monto,
                    Interes = c.Interes,
                    SaldoPendiente = c.Saldo,
                    FecVto = DateTime.Today.AddDays(c.DiasHastaVencimiento),
                    IdEstado = c.DiasHastaVencimiento < 0 ? 3 : 1
                });
            }

            await db.SaveChangesAsync();
        }

        private static TestCurrentUserService UsuarioAdmin() => new() { PrestamistaId = 1, EmpresaId = 1, Rol = "Admin" };

        private static PagoService CrearPagoService(PrestaProContext db) =>
            new(db, Mock.Of<IMapper>(), UsuarioAdmin(), new CalculadoraService());

        private static PrestamoService CrearPrestamoService(PrestaProContext db) =>
            new(db, Mock.Of<IMapper>(), new CalculadoraService(), Mock.Of<IPrestamistaService>(), UsuarioAdmin());

        [Fact]
        public void CalcularInteresMoratorio_TasaCero_NoGeneraPunitorios()
        {
            var mora = new CalculadoraService().CalcularInteresMoratorio(10000, DateTime.Today.AddDays(-10), DateTime.Today, tasaDiaria: 0m);

            Assert.Equal(0m, mora);
        }

        [Fact]
        public async Task NewPago_PagoParcialSobreCuotaEnMora_NoVuelveACobrarLaMoraYaPagada()
        {
            using var db = CrearContexto();
            await SembrarPrestamoAsync(db, (10000m, 1000m, 10000m, -10));
            var service = CrearPagoService(db);

            await service.NewPago(new Pago { IdCuota = 1, Monto = 500, FecPago = DateTime.Today, IdMedioPago = 1 });
            await service.NewPago(new Pago { IdCuota = 1, Monto = 10500, FecPago = DateTime.Today, IdMedioPago = 1 });

            var pagos = await db.Pagos.OrderBy(p => p.IdPago).ToListAsync();
            Assert.Equal(500m, pagos[0].MontoMora);
            Assert.Equal(500m, pagos[1].MontoMora);
            Assert.Equal(1000m, pagos.Sum(p => p.MontoMora));

            var cuota = await db.Cuotas.FindAsync(1);
            Assert.Equal(2, cuota!.IdEstado);
            Assert.Equal(0m, cuota.SaldoPendiente);
            Assert.Equal(2, (await db.Prestamos.FindAsync(IdPrestamo))!.IdEstado);
        }

        [Fact]
        public async Task NewPago_PagosParciales_NoDuplicanElInteresImputado()
        {
            using var db = CrearContexto();
            await SembrarPrestamoAsync(db, (11000m, 1000m, 11000m, 15));
            var service = CrearPagoService(db);

            await service.NewPago(new Pago { IdCuota = 1, Monto = 600, FecPago = DateTime.Today, IdMedioPago = 1 });
            await service.NewPago(new Pago { IdCuota = 1, Monto = 600, FecPago = DateTime.Today, IdMedioPago = 1 });

            var pagos = await db.Pagos.OrderBy(p => p.IdPago).ToListAsync();
            Assert.Equal(600m, pagos[0].MontoInteres);
            Assert.Equal(0m, pagos[0].MontoCapital);
            Assert.Equal(400m, pagos[1].MontoInteres);
            Assert.Equal(200m, pagos[1].MontoCapital);
            Assert.Equal(9800m, (await db.Cuotas.FindAsync(1))!.SaldoPendiente);
        }

        [Fact]
        public async Task NewPago_PagoParcialSobreCuotaVencida_ConservaElEstadoVencida()
        {
            using var db = CrearContexto();
            await SembrarPrestamoAsync(db, (10000m, 1000m, 10000m, -3));

            await CrearPagoService(db).NewPago(new Pago { IdCuota = 1, Monto = 2000, FecPago = DateTime.Today, IdMedioPago = 1 });

            Assert.Equal(3, (await db.Cuotas.FindAsync(1))!.IdEstado);
        }

        [Fact]
        public async Task PagoCascada_RespetaLaMoraYaCobradaEnPagosAnteriores()
        {
            using var db = CrearContexto();
            await SembrarPrestamoAsync(db, (10000m, 1000m, 10000m, -10));
            db.Pagos.Add(new Pago { IdPago = 900, IdCuota = 1, Monto = 600, MontoMora = 600, Estado = "Aprobado", FecPago = DateTime.Today.AddDays(-1), IdMedioPago = 1 });
            await db.SaveChangesAsync();

            var respuesta = await CrearPagoService(db).RegistrarPagoCascadaAsync(new PagoCascadaRequestDTO { IdPrestamo = IdPrestamo, MontoTotal = 10400, IdMedioPago = 1 });

            Assert.Equal(400m, respuesta.MontoMoraTotal);
            Assert.True(respuesta.PrestamoFinalizado);
            Assert.Equal(2, (await db.Cuotas.FindAsync(1))!.IdEstado);
        }

        [Fact]
        public async Task PayoffPreview_CuotaFuturaConInteresYaCobrado_NoSubestimaElCapital()
        {
            using var db = CrearContexto();
            await SembrarPrestamoAsync(db, (1100m, 100m, 1000m, 20));

            var preview = await CrearPrestamoService(db).GetPayoffPreview(IdPrestamo);

            Assert.Equal(1000m, preview.CapitalPendienteNeto);
            Assert.Equal(0m, preview.InteresesFuturosBonificados);
            Assert.Equal(1000m, preview.TotalLiquidacion);
        }

        [Fact]
        public async Task PayoffPreview_CuotaVencida_IncluyeInteresDevengadoYMoraPendiente()
        {
            using var db = CrearContexto();
            await SembrarPrestamoAsync(db, (1100m, 100m, 1100m, -5), (1100m, 100m, 1100m, 25));

            var preview = await CrearPrestamoService(db).GetPayoffPreview(IdPrestamo);

            Assert.Equal(2200m, preview.SaldoTotalSinDescuento);
            Assert.Equal(100m, preview.InteresesFuturosBonificados);
            Assert.Equal(55m, preview.MoraAcumulada);
            Assert.Equal(2155m, preview.TotalLiquidacion);
            Assert.Equal(preview.SaldoTotalSinDescuento - preview.InteresesFuturosBonificados + preview.MoraAcumulada, preview.TotalLiquidacion);
        }

        [Fact]
        public async Task EjecutarPayoff_ValidaElMontoYRegistraElDesgloseContable()
        {
            using var db = CrearContexto();
            await SembrarPrestamoAsync(db, (1100m, 100m, 1100m, -5), (1100m, 100m, 1100m, 25));
            var service = CrearPrestamoService(db);

            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.EjecutarPayoff(IdPrestamo, new PayoffRequestDTO { IdPrestamo = IdPrestamo, MontoLiquidacion = 1, IdMedioPago = 1 }));
            Assert.Empty(db.Pagos);

            Assert.True(await service.EjecutarPayoff(IdPrestamo, new PayoffRequestDTO { IdPrestamo = IdPrestamo, MontoLiquidacion = 2155, IdMedioPago = 1 }));

            var prestamo = await db.Prestamos.FindAsync(IdPrestamo);
            Assert.Equal(2, prestamo!.IdEstado);
            Assert.Equal(0m, prestamo.SaldoRestante);
            var pago = await db.Pagos.SingleAsync();
            Assert.Equal(55m, pago.MontoMora);
            Assert.Equal(100m, pago.MontoInteres);
            Assert.Equal(2000m, pago.MontoCapital);
            Assert.Equal(pago.IdPago, (await db.CajaMovimientos.SingleAsync()).IdPago);
        }

        [Fact]
        public async Task EjecutarPayoff_DescuentoExplicitoCubreLaDiferencia()
        {
            using var db = CrearContexto();
            await SembrarPrestamoAsync(db, (1100m, 100m, 1100m, -5), (1100m, 100m, 1100m, 25));

            Assert.True(await CrearPrestamoService(db).EjecutarPayoff(IdPrestamo,
                new PayoffRequestDTO { IdPrestamo = IdPrestamo, MontoLiquidacion = 2100, DescuentoQuitaMora = 55, IdMedioPago = 1 }));

            var pago = await db.Pagos.SingleAsync();
            Assert.Equal(0m, pago.MontoMora);
            Assert.Equal(55m, pago.Descuento);
        }

        [Fact]
        public async Task RefinanciacionPreview_NoConsolidaInteresesFuturos()
        {
            using var db = CrearContexto();
            await SembrarPrestamoAsync(db, (1100m, 100m, 1100m, -5), (1100m, 100m, 1100m, 25));

            var preview = await CrearPrestamoService(db).GetRefinanciacionPreview(IdPrestamo);

            Assert.Equal(2000m, preview.CapitalPendiente);
            Assert.Equal(100m, preview.InteresesPendientes);
            Assert.Equal(55m, preview.PunitoriosMora);
            Assert.Equal(2155m, preview.DeudaTotalConsolidada);
            Assert.Equal(preview.CapitalPendiente + preview.InteresesPendientes + preview.PunitoriosMora, preview.DeudaTotalConsolidada);
        }

        [Fact]
        public async Task CuotaService_MiembroDelEquipo_AccedeALasCuotasDeSuEmpresa()
        {
            using var db = CrearContexto();
            await SembrarPrestamoAsync(db, (1100m, 100m, 1100m, 10));
            var cobrador = new TestCurrentUserService { PrestamistaId = 7, EmpresaId = 1, Rol = "Cobrador" };

            var result = await new CuotaService(db, cobrador).GetById(1);

            Assert.True(result.IsSuccess);
        }

        // ------------------------------------------------------------ Base relacional real (SQLite)

        private static async Task<(PrestaProContext Db, SqliteConnection Conexion, Cuota Cuota, int TenantId)> CrearEscenarioSqliteAsync()
        {
            var conexion = new SqliteConnection("DataSource=:memory:");
            conexion.Open();
            var db = new PrestaProContext(new DbContextOptionsBuilder<PrestaProContext>().UseSqlite(conexion).Options);
            db.Database.EnsureCreated();
            DbInitializer.SeedLookups(db);

            var prestamista = new Prestamista { Nombre = "Fin", Apellido = "Ciera", Usuario = "fin", ContraseniaHash = "h" };
            db.Prestamistas.Add(prestamista);
            await db.SaveChangesAsync();
            prestamista.EmpresaId = prestamista.Id;

            db.Prestatarios.Add(new Prestatario { Dni = DniCliente, Nombre = "Luis", Apellido = "Sosa", Telefono = "1155556666", IdPrestamista = prestamista.Id, EsActivo = true });
            var prestamo = new Prestamo
            {
                IdPrestamista = prestamista.Id,
                DniPrestatario = DniCliente,
                MontoOtorgado = 10000,
                SaldoRestante = 11000,
                CantidadCtas = 1,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today,
                Fec1erVto = DateTime.Today.AddDays(7),
                IdSistAmortizacion = 1,
                TasaInteres = 10,
                Moneda = "ARS"
            };
            db.Prestamos.Add(prestamo);
            await db.SaveChangesAsync();

            var cuota = new Cuota { IdPrestamo = prestamo.IdPrestamo, NroCuota = 1, Monto = 11000, SaldoPendiente = 11000, Interes = 1000, FecVto = DateTime.Today.AddDays(7), IdEstado = 1 };
            db.Cuotas.Add(cuota);
            await db.SaveChangesAsync();

            return (db, conexion, cuota, prestamista.Id);
        }

        [Fact]
        public async Task CobroExpress_EnBaseRelacional_VinculaElMovimientoDeCajaConElPago()
        {
            var (db, conexion, cuota, tenantId) = await CrearEscenarioSqliteAsync();
            using (conexion)
            using (db)
            {
                var cobrador = new TestCurrentUserService { PrestamistaId = tenantId, EmpresaId = tenantId, Rol = "Cobrador" };

                var respuesta = await new RutaCobranzaService(db, cobrador)
                    .RegistrarCobroExpress(new CobroExpressRequestDTO { IdCuota = cuota.IdCuota, Monto = 1500, IdMedioPago = 1 });

                Assert.True(respuesta.Success);
                Assert.True(respuesta.IdPago > 0);
                Assert.Equal(respuesta.IdPago, (await db.CajaMovimientos.SingleAsync()).IdPago);
                var pago = await db.Pagos.SingleAsync();
                Assert.Equal(1000m, pago.MontoInteres);
                Assert.Equal(500m, pago.MontoCapital);
            }
        }

        [Fact]
        public async Task PagoOnline_EnBaseRelacional_PersisteTodoEnUnaSolaOperacion()
        {
            var (db, conexion, cuota, tenantId) = await CrearEscenarioSqliteAsync();
            using (conexion)
            using (db)
            {
                var resultado = await new PagoOnlineService(db).ProcesarPagoOnlineAsync(cuota.IdCuota, 11000, "MercadoPago", "EXT-SQL-1", tenantId);

                Assert.True(resultado.Exitoso);
                Assert.Equal("Saldada", resultado.EstadoCuotaResultante);
                Assert.Equal(resultado.IdPago, (await db.CajaMovimientos.SingleAsync()).IdPago);
                Assert.Equal(2, (await db.Prestamos.SingleAsync()).IdEstado);
            }
        }
    }
}
