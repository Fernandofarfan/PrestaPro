using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Implementations;
using Xunit;

namespace PrestaPro.Tests
{
    public class TestCurrentUserService : ICurrentUserService
    {
        public int PrestamistaId { get; set; } = 1;
        public string Rol { get; set; } = "Admin";
        public string Sucursal { get; set; } = "Casa Central";
        public int EmpresaId { get; set; } = 1;
        public int TenantId => EmpresaId > 0 ? EmpresaId : PrestamistaId;
        public bool IsAdmin => Rol == "Admin";
        public bool IsSupervisor => Rol == "Supervisor";
        public bool IsCobrador => Rol == "Cobrador";
        public bool IsCajero => Rol == "Cajero";
    }

    public class RutaCobranzaTests
    {
        private PrestaProContext GetInMemoryContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<PrestaProContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .Options;
            return new PrestaProContext(options);
        }

        [Fact]
        public async Task GetHojaDeRuta_FiltersAndSortsCorrectly()
        {
            using var context = GetInMemoryContext("Test_Ruta_Cobro_List");

            var borrower = new Prestatario
            {
                Dni = 40111222,
                IdPrestamista = 1,
                Nombre = "Carlos",
                Apellido = "Ruiz",
                Domicilio = "Av. San Martin 123",
                Telefono = "3519876543"
            };
            context.Prestatarios.Add(borrower);

            var loan = new Prestamo
            {
                IdPrestamo = 404,
                DniPrestatario = 40111222,
                MontoOtorgado = 30000,
                CantidadCtas = 3,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today.AddDays(-10),
                Fec1erVto = DateTime.Today.AddDays(1),
                IdSistAmortizacion = 1,
                TasaInteres = 10,
                IdPrestamista = 1,
                SaldoRestante = 30000,
                FrecuenciaPago = 3, // Semanal
                Moneda = "ARS"
            };
            context.Prestamos.Add(loan);

            context.Cuotas.Add(new Cuota
            {
                IdCuota = 801,
                IdPrestamo = 404,
                NroCuota = 1,
                Monto = 10000,
                SaldoPendiente = 10000,
                FecVto = DateTime.Today.AddDays(1),
                IdEstado = 1,
                Interes = 1000
            });
            await context.SaveChangesAsync();

            var currentUserService = new TestCurrentUserService { PrestamistaId = 1 };
            var service = new RutaCobranzaService(context, currentUserService);

            var items = await service.GetHojaDeRuta(DateTime.Today, 3);

            Assert.NotNull(items);
            Assert.Single(items);
            Assert.Equal("Carlos Ruiz", items[0].NombrePrestatario);
            Assert.Equal("Av. San Martin 123", items[0].Domicilio);
            Assert.Equal(10000, items[0].MontoCuota);
        }

        [Fact]
        public async Task RegistrarCobroExpress_AppliesPaymentAndReturnsUpdatedBalance()
        {
            using var context = GetInMemoryContext("Test_Ruta_Cobro_Express");

            var borrower = new Prestatario { Dni = 40333444, IdPrestamista = 1, Nombre = "Elena", Apellido = "Vazquez" };
            context.Prestatarios.Add(borrower);

            var loan = new Prestamo
            {
                IdPrestamo = 505,
                DniPrestatario = 40333444,
                MontoOtorgado = 20000,
                CantidadCtas = 2,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today,
                Fec1erVto = DateTime.Today.AddDays(1),
                IdSistAmortizacion = 1,
                TasaInteres = 5,
                IdPrestamista = 1,
                SaldoRestante = 20000,
                Moneda = "ARS"
            };
            context.Prestamos.Add(loan);

            var cuota = new Cuota
            {
                IdCuota = 901,
                IdPrestamo = 505,
                NroCuota = 1,
                Monto = 10000,
                SaldoPendiente = 10000,
                FecVto = DateTime.Today.AddDays(1),
                IdEstado = 1
            };
            context.Cuotas.Add(cuota);
            await context.SaveChangesAsync();

            var currentUserService = new TestCurrentUserService { PrestamistaId = 1 };
            var service = new RutaCobranzaService(context, currentUserService);

            var result = await service.RegistrarCobroExpress(new CobroExpressRequestDTO
            {
                IdCuota = 901,
                Monto = 10000,
                IdMedioPago = 1,
                Observaciones = "Cobrado en efectivo en puerta"
            });

            Assert.True(result.Success);
            Assert.Equal(10000, result.MontoPagado);
            Assert.Equal(0, result.SaldoRestante);

            var updatedCuota = await context.Cuotas.FindAsync(901);
            Assert.NotNull(updatedCuota);
            Assert.Equal(2, updatedCuota.IdEstado); // Saldada
        }
    }
}
