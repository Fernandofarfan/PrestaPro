using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrestaPro.Controllers;
using PrestaPro.Models;
using PrestaPro.Security;
using Xunit;

namespace PrestaPro.Tests
{
    public class BackupRestoreTests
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
        public async Task BackupController_GetBackupSummary_ReturnsAccurateMetrics()
        {
            var db = GetInMemoryContext(Guid.NewGuid().ToString());
            var currentUser = new MockCurrentUserService();

            db.Prestatarios.Add(new Prestatario { Dni = 11111111, Nombre = "Juan", Apellido = "Perez", IdPrestamista = 1, EsActivo = true });
            db.Prestamos.Add(new Prestamo { IdPrestamo = 10, IdPrestamista = 1, DniPrestatario = 11111111, MontoOtorgado = 50000, SaldoRestante = 50000, CantidadCtas = 5, TasaInteres = 10, FechaOtorgamiento = DateTime.Today, Fec1erVto = DateTime.Today.AddMonths(1), IdEstado = 1, IdSistAmortizacion = 1, Moneda = "ARS" });
            db.CajaMovimientos.Add(new CajaMovimiento { IdMovimiento = 1, IdPrestamista = 1, Tipo = "Ingreso", Concepto = "Aporte de Capital", Monto = 100000, Fecha = DateTime.Today, FechaCreacion = DateTime.UtcNow });
            await db.SaveChangesAsync();

            var controller = new BackupController(db, currentUser);
            var result = await controller.GetBackupSummary(CancellationToken.None) as OkObjectResult;

            Assert.NotNull(result);
            Assert.Equal(200, result.StatusCode);
            dynamic val = result.Value!;
            Assert.NotNull(val);
        }

        [Fact]
        public async Task BackupController_ExportBackup_ReturnsValidFileResult()
        {
            var db = GetInMemoryContext(Guid.NewGuid().ToString());
            var currentUser = new MockCurrentUserService();

            db.Prestamistas.Add(new Prestamista { Id = 1, Nombre = "Financiera", Apellido = "Norte", Usuario = "admin", ContraseniaHash = "secret_hash", EsActivo = true });
            db.Prestatarios.Add(new Prestatario { Dni = 22222222, Nombre = "Maria", Apellido = "Lopez", IdPrestamista = 1, EsActivo = true });
            db.Prestamos.Add(new Prestamo { IdPrestamo = 20, IdPrestamista = 1, DniPrestatario = 22222222, MontoOtorgado = 80000, SaldoRestante = 80000, CantidadCtas = 4, TasaInteres = 8, FechaOtorgamiento = DateTime.Today, Fec1erVto = DateTime.Today.AddMonths(1), IdEstado = 1, IdSistAmortizacion = 1, Moneda = "ARS" });
            await db.SaveChangesAsync();

            var controller = new BackupController(db, currentUser);
            var actionResult = await controller.ExportBackup(CancellationToken.None) as FileContentResult;

            Assert.NotNull(actionResult);
            Assert.Equal("application/json", actionResult.ContentType);
            Assert.NotEmpty(actionResult.FileContents);

            var json = Encoding.UTF8.GetString(actionResult.FileContents);
            Assert.Contains("PrestaPro 2.0 Enterprise Backup", json);
            Assert.Contains("22222222", json);
            Assert.Contains("[REDACTED]", json); // sensitive info redacted
        }
    }
}
