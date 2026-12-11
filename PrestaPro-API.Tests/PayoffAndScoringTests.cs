using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.Controllers;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Models.EntidadesApisTerceros;
using PrestaPro.Models.Enums;
using PrestaPro.Security;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Interfaces;
using PrestaPro.Services.Interfaces.Clients;
using Xunit;

namespace PrestaPro.Tests
{
    public class FakeBcraDeudoresService : IBcraDeudoresService
    {
        public Task<DeudaResponse?> GetDeudasByCuitAsync(long cuit, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<DeudaResponse?>(new DeudaResponse
            {
                Cuit = cuit,
                Deudas = new List<EntidadDeuda>
                {
                    new() { Situacion = SituacionCrediticia.Normal, Monto = 0, Entidad = "Banco Santander" }
                }
            });
        }
    }

    public class PayoffAndScoringTests
    {
        private PrestaProContext GetInMemoryContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<PrestaProContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .Options;
            return new PrestaProContext(options);
        }

        [Fact]
        public void CalculadoraService_ExcluirDomingos_NoGeneraVencimientosEnDomingo()
        {
            var service = new CalculadoraService();
            // Start on Friday 2026-08-21
            var entry = new SimulacionPrestamoEntryDTO
            {
                MontoPrestamo = 50000,
                CantidadCuotas = 7,
                InteresMensual = 10,
                FechaInicio = new DateTime(2026, 8, 21),
                FrecuenciaPago = 4, // Diario
                IdSistAmortizacion = 1,
                ExcluirDomingos = true
            };

            var result = service.CalcularSimulacion(entry);

            Assert.Equal(7, result.DetalleCuotas.Count);
            foreach (var cuota in result.DetalleCuotas)
            {
                Assert.NotNull(cuota.FechaVencimiento);
                Assert.NotEqual(DayOfWeek.Sunday, cuota.FechaVencimiento.Value.DayOfWeek);
            }
        }

        [Fact]
        public async Task EvaluacionCrediticiaService_CalcularScoring_RetornaScoreYCategoriaCorrecta()
        {
            var db = GetInMemoryContext("TestScoringDb");
            
            var prestatario = new Prestatario
            {
                Dni = 35123456,
                IdPrestamista = 1,
                Nombre = "Juan",
                Apellido = "Pérez",
                EsActivo = true
            };
            db.Prestatarios.Add(prestatario);

            var prestamo = new Prestamo
            {
                IdPrestamo = 10,
                IdPrestamista = 1,
                DniPrestatario = 35123456,
                MontoOtorgado = 50000,
                SaldoRestante = 0,
                CantidadCtas = 2,
                IdEstado = 2, // Finalizado
                FechaOtorgamiento = DateTime.Today.AddMonths(-2),
                Fec1erVto = DateTime.Today.AddMonths(-1)
            };
            db.Prestamos.Add(prestamo);

            var cuota1 = new Cuota { IdCuota = 101, IdPrestamo = 10, NroCuota = 1, Monto = 25000, IdEstado = 2, FecVto = DateTime.Today.AddMonths(-1) };
            var cuota2 = new Cuota { IdCuota = 102, IdPrestamo = 10, NroCuota = 2, Monto = 25000, IdEstado = 2, FecVto = DateTime.Today };
            db.Cuotas.AddRange(cuota1, cuota2);

            var pago1 = new Pago { IdPago = 201, IdCuota = 101, Monto = 25000, FecPago = DateTime.Today.AddMonths(-1), Estado = "Aprobado", Saldo = 0, IdMedioPago = 1 };
            var pago2 = new Pago { IdPago = 202, IdCuota = 102, Monto = 25000, FecPago = DateTime.Today, Estado = "Aprobado", Saldo = 0, IdMedioPago = 1 };
            db.Pagos.AddRange(pago1, pago2);

            await db.SaveChangesAsync();

            var fakeBcra = new FakeBcraDeudoresService();
            var scoringService = new EvaluacionCrediticiaService(fakeBcra, db);
            var result = await scoringService.CalcularScoringAsync(35123456);

            Assert.NotNull(result);
            Assert.True(result.Score >= 700);
            Assert.Contains(result.Categoria, new[] { "A+", "A" });
            Assert.True(result.PorcentajePuntualidad >= 90);
            Assert.True(result.PrestamosCanceladosExitosamente == 1);
            Assert.NotEmpty(result.FactoresPositivos);
        }

        [Fact]
        public async Task PortalService_GetReceiptVerification_RetornaDatosValidos()
        {
            var db = GetInMemoryContext("TestReceiptDb");

            var prestamista = new Prestamista
            {
                Id = 1,
                Nombre = "Carlos",
                Apellido = "Prestamista",
                NombreFantasia = "CrediYa Finanzas",
                Cuit = "30-71234567-9",
                Direccion = "Av. Santa Fe 1234",
                EsActivo = true,
                Usuario = "carlos",
                ContraseniaHash = "hash"
            };
            db.Prestamistas.Add(prestamista);

            var prestatario = new Prestatario
            {
                Dni = 40111222,
                Nombre = "Lucia",
                Apellido = "Gomez",
                IdPrestamista = 1,
                EsActivo = true
            };
            db.Prestatarios.Add(prestatario);

            var prestamo = new Prestamo
            {
                IdPrestamo = 50,
                IdPrestamista = 1,
                DniPrestatario = 40111222,
                MontoOtorgado = 100000,
                SaldoRestante = 50000,
                CantidadCtas = 2,
                IdEstado = 1,
                Moneda = "ARS"
            };
            db.Prestamos.Add(prestamo);

            var medio = new MediosDePago { IdMedioPago = 1, Descripcion = "Efectivo", Moneda = "ARS" };
            db.MediosDePagos.Add(medio);

            var cuota = new Cuota { IdCuota = 501, IdPrestamo = 50, NroCuota = 1, Monto = 50000, IdEstado = 2, FecVto = DateTime.Today };
            db.Cuotas.Add(cuota);

            var pago = new Pago { IdPago = 999, IdCuota = 501, Monto = 50000, FecPago = DateTime.Today, Estado = "Aprobado", Saldo = 0, IdMedioPago = 1 };
            db.Pagos.Add(pago);

            await db.SaveChangesAsync();

            var portalService = new PortalService(db);
            var result = await portalService.GetReceiptVerification(999);

            Assert.True(result.Valido);
            Assert.Equal("REC-000999", result.NumeroComprobante);
            Assert.Equal(50000, result.Monto);
            Assert.Equal("CrediYa Finanzas", result.PrestamistaNombre);
            Assert.Equal("Lucia G.", result.PrestatarioNombre);
            Assert.Equal("*****222", result.PrestatarioDni);
        }
    }
}
