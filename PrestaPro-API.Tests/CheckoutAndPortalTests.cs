using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Implementations;
using Xunit;

namespace PrestaPro.Tests
{
    public class CheckoutAndPortalTests
    {
        private PrestaProContext GetInMemoryContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<PrestaProContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .Options;
            return new PrestaProContext(options);
        }

        [Fact]
        public async Task CreatePaymentPreference_ReturnsValidPreferenceAndQr()
        {
            using var context = GetInMemoryContext("Test_Checkout_Preference");
            
            // Seed borrower, loan, installment
            var borrower = new Prestatario { Dni = 12345678, IdPrestamista = 1, Nombre = "Juan", Apellido = "Perez", Correo = "juan@test.com" };
            context.Prestatarios.Add(borrower);

            var loan = new Prestamo
            {
                IdPrestamo = 101,
                DniPrestatario = 12345678,
                MontoOtorgado = 50000,
                CantidadCtas = 5,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today,
                Fec1erVto = DateTime.Today.AddMonths(1),
                IdSistAmortizacion = 1,
                TasaInteres = 10,
                IdPrestamista = 1,
                SaldoRestante = 50000,
                Moneda = "ARS"
            };
            context.Prestamos.Add(loan);

            var cuota = new Cuota
            {
                IdCuota = 501,
                IdPrestamo = 101,
                NroCuota = 1,
                Monto = 10000,
                SaldoPendiente = 10000,
                FecVto = DateTime.Today.AddMonths(1),
                IdEstado = 1,
                Interes = 1000
            };
            context.Cuotas.Add(cuota);
            await context.SaveChangesAsync();

            var service = new CheckoutService(context);

            var result = await service.CreatePaymentPreference(new GeneratePaymentLinkRequestDTO
            {
                IdCuota = 501,
                IdPrestamo = 101,
                Monto = 10000,
                Moneda = "ARS"
            });

            Assert.NotNull(result);
            Assert.False(string.IsNullOrWhiteSpace(result.PreferenceId));
            Assert.Contains("mercadopago.com.ar", result.CheckoutUrl);
            Assert.False(string.IsNullOrWhiteSpace(result.QrData));
            Assert.Equal(10000, result.Monto);
            Assert.Equal("ARS", result.Moneda);
        }

        [Fact]
        public async Task ProcessWebhook_AppliesPaymentAndUpdatesTreasury()
        {
            using var context = GetInMemoryContext("Test_Checkout_Webhook");

            var loan = new Prestamo
            {
                IdPrestamo = 202,
                DniPrestatario = 12345678,
                MontoOtorgado = 20000,
                CantidadCtas = 2,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today,
                Fec1erVto = DateTime.Today.AddMonths(1),
                IdSistAmortizacion = 1,
                TasaInteres = 10,
                IdPrestamista = 1,
                SaldoRestante = 20000,
                Moneda = "ARS"
            };
            context.Prestamos.Add(loan);

            var cuota = new Cuota
            {
                IdCuota = 601,
                IdPrestamo = 202,
                NroCuota = 1,
                Monto = 10000,
                SaldoPendiente = 10000,
                FecVto = DateTime.Today.AddMonths(1),
                IdEstado = 1,
                Interes = 1000
            };
            context.Cuotas.Add(cuota);
            await context.SaveChangesAsync();

            var service = new CheckoutService(context);

            var result = await service.ProcessWebhook(new WebhookPaymentPayloadDTO
            {
                ExternalReference = "CUOTA-601-999999",
                Amount = 10000,
                Status = "approved"
            });

            Assert.True(result.Success);
            Assert.Equal(601, result.IdCuota);

            var updatedCuota = await context.Cuotas.FindAsync(601);
            Assert.NotNull(updatedCuota);
            Assert.Equal(2, updatedCuota.IdEstado); // Saldada
            Assert.Equal(0, updatedCuota.SaldoPendiente);

            // Verify Cash Movement was registered
            var cashMovement = await context.CajaMovimientos.FirstOrDefaultAsync(m => m.IdPrestamo == 202);
            Assert.NotNull(cashMovement);
            Assert.Equal(10000, cashMovement.Monto);
            Assert.Equal("Ingreso", cashMovement.Tipo);
        }

        [Fact]
        public async Task PortalService_GetBorrowerAccountSummary_ReturnsCorrectLoansAndInstallments()
        {
            using var context = GetInMemoryContext("Test_Portal_Summary");

            var borrower = new Prestatario
            {
                Dni = 99887766,
                IdPrestamista = 1,
                Nombre = "Mariana",
                Apellido = "Gomez",
                Telefono = "3511234567",
                Correo = "mariana@test.com"
            };
            context.Prestatarios.Add(borrower);

            var loan = new Prestamo
            {
                IdPrestamo = 303,
                DniPrestatario = 99887766,
                MontoOtorgado = 15000,
                CantidadCtas = 3,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today,
                Fec1erVto = DateTime.Today.AddMonths(1),
                IdSistAmortizacion = 1,
                TasaInteres = 5,
                IdPrestamista = 1,
                SaldoRestante = 15000,
                Moneda = "ARS"
            };
            context.Prestamos.Add(loan);

            context.Cuotas.Add(new Cuota { IdCuota = 701, IdPrestamo = 303, NroCuota = 1, Monto = 5000, SaldoPendiente = 5000, FecVto = DateTime.Today.AddMonths(1), IdEstado = 1 });
            context.Cuotas.Add(new Cuota { IdCuota = 702, IdPrestamo = 303, NroCuota = 2, Monto = 5000, SaldoPendiente = 5000, FecVto = DateTime.Today.AddMonths(2), IdEstado = 1 });
            context.Cuotas.Add(new Cuota { IdCuota = 703, IdPrestamo = 303, NroCuota = 3, Monto = 5000, SaldoPendiente = 5000, FecVto = DateTime.Today.AddMonths(3), IdEstado = 1 });
            await context.SaveChangesAsync();

            var service = new PortalService(context);
            var summary = await service.GetBorrowerAccountSummary(99887766);

            Assert.NotNull(summary);
            Assert.Equal("Mariana", summary.Nombre);
            Assert.Single(summary.Prestamos);
            Assert.Equal(3, summary.Prestamos[0].Cuotas.Count);
        }
    }
}
