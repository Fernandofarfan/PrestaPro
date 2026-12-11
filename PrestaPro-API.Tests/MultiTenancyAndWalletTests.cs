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
using Xunit;

namespace PrestaPro.Tests
{
    public class MultiTenancyAndWalletTests
    {
        private PrestaProContext GetInMemoryContext(string dbName, ICurrentUserService? currentUserService = null)
        {
            var options = new DbContextOptionsBuilder<PrestaProContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            return new PrestaProContext(options, currentUserService);
        }

        private IMapper GetMapper()
        {
            var mock = new Mock<IMapper>();
            return mock.Object;
        }

        [Fact]
        public async Task PaymentOverpayment_CreditsBorrowerWallet_SaldoAFavor()
        {
            var db = GetInMemoryContext("TestWalletOverpaymentDb");
            var mockUser = new Mock<ICurrentUserService>();
            mockUser.Setup(u => u.PrestamistaId).Returns(1);
            mockUser.Setup(u => u.TenantId).Returns(1);

            var prestamista = new Prestamista { Id = 1, Nombre = "Financiera", Apellido = "Sur", Usuario = "finsur", ContraseniaHash = "h" };
            var prestatario = new Prestatario { Dni = 99887766, Nombre = "Lucas", Apellido = "Gomez", IdPrestamista = 1, EsActivo = true, SaldoAFavor = 0 };
            var prestamo = new Prestamo
            {
                IdPrestamo = 10,
                IdPrestamista = 1,
                DniPrestatario = 99887766,
                MontoOtorgado = 5000,
                SaldoRestante = 5000,
                CantidadCtas = 1,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today
            };
            var cuota = new Cuota
            {
                IdCuota = 10,
                IdPrestamo = 10,
                NroCuota = 1,
                Monto = 5000,
                SaldoPendiente = 5000,
                IdEstado = 1,
                FecVto = DateTime.Today.AddDays(15)
            };
            var medio = new MediosDePago { IdMedioPago = 1, Descripcion = "Efectivo", Moneda = "ARS" };

            db.Prestamistas.Add(prestamista);
            db.Prestatarios.Add(prestatario);
            db.Prestamos.Add(prestamo);
            db.Cuotas.Add(cuota);
            db.MediosDePagos.Add(medio);
            await db.SaveChangesAsync();

            var service = new PagoService(db, GetMapper(), mockUser.Object, new CalculadoraService());

            // Paga 7000 cuando la cuota es de 5000 -> Excedente de 2000
            var pago = new Pago
            {
                IdCuota = 10,
                Monto = 7000,
                FecPago = DateTime.Today,
                IdMedioPago = 1
            };

            var result = await service.NewPago(pago);
            Assert.True(result);

            var updatedCuota = await db.Cuotas.FindAsync(10);
            Assert.Equal(0, updatedCuota!.SaldoPendiente);
            Assert.Equal(2, updatedCuota.IdEstado);

            var updatedPrestatario = await db.Prestatarios.FindAsync(1, 99887766);
            Assert.NotNull(updatedPrestatario);
            Assert.Equal(2000, updatedPrestatario.SaldoAFavor);

            var updatedPago = await db.Pagos.FirstOrDefaultAsync(p => p.IdCuota == 10);
            Assert.NotNull(updatedPago);
            Assert.Equal(2000, updatedPago.SaldoAFavorGenerado);
        }

        [Fact]
        public void CalculadoraService_InternationalHolidays_IdentifiesCountryDates()
        {
            // 20 de Julio es Independencia de Colombia
            var colombiaIndependence = new DateTime(2026, 7, 20);
            Assert.True(CalculadoraService.EsFeriado(colombiaIndependence, "CO"));

            // 16 de Septiembre es Independencia de México
            var mexicoIndependence = new DateTime(2026, 9, 16);
            Assert.True(CalculadoraService.EsFeriado(mexicoIndependence, "MX"));

            // 25 de Mayo es Revolución de Mayo (Argentina)
            var mayoArgentina = new DateTime(2026, 5, 25);
            Assert.True(CalculadoraService.EsFeriado(mayoArgentina, "AR"));

            // Un día ordinario no debe ser feriado
            var randomWorkDay = new DateTime(2026, 6, 10);
            Assert.False(CalculadoraService.EsFeriado(randomWorkDay, "AR"));
        }

        [Fact]
        public async Task MultiTenancy_GlobalQueryFilter_EnforcesIsolationPerTenant()
        {
            var mockUserTenant1 = new Mock<ICurrentUserService>();
            mockUserTenant1.Setup(u => u.TenantId).Returns(1);

            var db = GetInMemoryContext("TestMultiTenancyFilterDb", mockUserTenant1.Object);

            db.Prestamos.AddRange(
                new Prestamo { IdPrestamo = 101, IdPrestamista = 1, MontoOtorgado = 10000, SaldoRestante = 10000, FechaOtorgamiento = DateTime.Today },
                new Prestamo { IdPrestamo = 102, IdPrestamista = 2, MontoOtorgado = 20000, SaldoRestante = 20000, FechaOtorgamiento = DateTime.Today }
            );
            await db.SaveChangesAsync();

            // Tenant 1 should only see its own loan
            var tenant1Loans = await db.Prestamos.ToListAsync();
            Assert.Single(tenant1Loans);
            Assert.Equal(101, tenant1Loans[0].IdPrestamo);

            // SuperAdmin or Unfiltered query can bypass with IgnoreQueryFilters
            var allLoans = await db.Prestamos.IgnoreQueryFilters().ToListAsync();
            Assert.Equal(2, allLoans.Count);
        }
    }
}
