using System;
using System.Linq;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using PrestaPro.Data;
using PrestaPro.Models;
using Xunit;

namespace PrestaPro.Tests
{
    public class SchemaSynchronizerTests
    {
        [Fact]
        public void SincronizarEsquema_EnSqlite_RestauraTablasYColumnasFaltantesSinPerderDatos()
        {
            using var conexion = new SqliteConnection("DataSource=:memory:");
            conexion.Open();
            using var db = new PrestaProContext(new DbContextOptionsBuilder<PrestaProContext>().UseSqlite(conexion).Options);
            db.Database.EnsureCreated();
            db.Prestamistas.Add(new Prestamista { Nombre = "Ana", Apellido = "Paz", Usuario = "ana", ContraseniaHash = "h" });
            db.SaveChanges();

            Assert.Empty(SchemaSynchronizer.SincronizarEsquema(db));

            db.Database.ExecuteSqlRaw("DROP TABLE IdempotencyRecords");
            db.Database.ExecuteSqlRaw("ALTER TABLE Prestamos DROP COLUMN SeguroVida");
            db.Database.ExecuteSqlRaw("ALTER TABLE Prestamistas DROP COLUMN IntentosFallidos");

            var cambios = SchemaSynchronizer.SincronizarEsquema(db);

            Assert.Contains(cambios, c => c.Contains("IdempotencyRecords"));
            Assert.Contains(cambios, c => c.Contains("SeguroVida"));
            Assert.Contains(cambios, c => c.Contains("IntentosFallidos"));

            db.ChangeTracker.Clear();
            var prestamista = db.Prestamistas.Single();
            Assert.Equal("ana", prestamista.Usuario);
            Assert.Equal(0, prestamista.IntentosFallidos);

            db.IdempotencyRecords.Add(new IdempotencyRecord { Key = "k", Path = "/api/test", Method = "POST", RequestHash = "h" });
            db.SaveChanges();
            Assert.Empty(SchemaSynchronizer.SincronizarEsquema(db));
        }

        [Theory]
        [InlineData("Postgres")]
        [InlineData("SqlServer")]
        public void CalcularOperacionesFaltantes_GeneraSqlAditivoParaElMotor(string motor)
        {
            var opciones = new DbContextOptionsBuilder<PrestaProContext>();
            if (motor == "Postgres")
                opciones.UseNpgsql("Host=localhost;Database=prestapro;Username=u;Password=p");
            else
                opciones.UseSqlServer("Server=localhost;Database=prestapro;Trusted_Connection=True;TrustServerCertificate=True");
            using var db = new PrestaProContext(opciones.Options);

            var modelo = db.GetService<IDesignTimeModel>().Model;
            var operacionesModelo = db.GetService<IMigrationsModelDiffer>().GetDifferences(null, modelo.GetRelationalModel());
            var esquemaExistente = operacionesModelo.OfType<CreateTableOperation>()
                .Where(t => t.Name != "IdempotencyRecords")
                .ToDictionary(
                    t => t.Name,
                    t => t.Columns.Select(c => c.Name).Where(c => c != "SeguroVida" && c != "IntentosFallidos").ToHashSet(StringComparer.OrdinalIgnoreCase),
                    StringComparer.OrdinalIgnoreCase);

            var faltantes = SchemaSynchronizer.CalcularOperacionesFaltantes(operacionesModelo, esquemaExistente);
            var sql = string.Join("\n", db.GetService<IMigrationsSqlGenerator>().Generate(faltantes, modelo).Select(c => c.CommandText));

            Assert.Single(faltantes.OfType<CreateTableOperation>());
            Assert.Equal(2, faltantes.OfType<AddColumnOperation>().Count());
            Assert.Contains("IdempotencyRecords", sql);
            Assert.Contains("SeguroVida", sql);
            Assert.Contains("IntentosFallidos", sql);
            Assert.Contains("DEFAULT", sql);
            Assert.DoesNotContain("DROP", sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ALTER COLUMN", sql, StringComparison.OrdinalIgnoreCase);
        }
    }
}
