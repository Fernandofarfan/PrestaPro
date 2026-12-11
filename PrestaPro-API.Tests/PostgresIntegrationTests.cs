using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PrestaPro.Data;
using PrestaPro.Models;
using PrestaPro.Services.Implementations;
using Xunit;

namespace PrestaPro.Tests
{
    /// <summary>Se ejecuta solo si PRESTAPRO_TEST_POSTGRES contiene una cadena de conexión (sin base de datos).</summary>
    public sealed class PostgresFactAttribute : FactAttribute
    {
        public PostgresFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PRESTAPRO_TEST_POSTGRES")))
                Skip = "Defina PRESTAPRO_TEST_POSTGRES para ejecutar las pruebas contra PostgreSQL.";
        }
    }

    public class PostgresIntegrationTests
    {
        private const int Dni = 30111222;

        private static PrestaProContext CrearContexto()
        {
            var cadena = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("PRESTAPRO_TEST_POSTGRES"))
            {
                Database = $"prestapro_test_{Guid.NewGuid():N}"
            };
            return new PrestaProContext(new DbContextOptionsBuilder<PrestaProContext>().UseNpgsql(cadena.ConnectionString).Options);
        }

        private static void SembrarEmpresas(PrestaProContext db)
        {
            db.Prestamistas.AddRange(
                new Prestamista { Id = 1, Nombre = "Norte", Apellido = "SA", NombreFantasia = "Financiera Norte", Usuario = "norte", ContraseniaHash = "h", EmpresaId = 1 },
                new Prestamista { Id = 2, Nombre = "Sur", Apellido = "SA", NombreFantasia = "Financiera Sur", Usuario = "sur", ContraseniaHash = "h", EmpresaId = 2 });
            db.SaveChanges();
        }

        private static Prestamo NuevoPrestamo(int id, int empresa) => new()
        {
            IdPrestamo = id,
            IdPrestamista = empresa,
            DniPrestatario = Dni,
            MontoOtorgado = 1000,
            SaldoRestante = 1000,
            CantidadCtas = 1,
            IdEstado = 1,
            FechaOtorgamiento = DateTime.Today,
            Fec1erVto = DateTime.Today.AddMonths(1),
            IdSistAmortizacion = 1,
            TasaInteres = 5,
            Moneda = "ARS"
        };

        [PostgresFact]
        public async Task InstalacionLimpia_CreaElEsquemaYPermiteElMismoDniEnDosEmpresas()
        {
            using var db = CrearContexto();
            try
            {
                DbInitializer.Initialize(db, seedDemoData: true);
                var empresas = db.Prestamistas.Where(p => p.Usuario == "demo" || p.Usuario == "admin").Select(p => p.Id).ToList();
                Assert.Equal(2, empresas.Count);

                foreach (var empresa in empresas)
                {
                    await new PrestatarioService(db, new HttpContextAccessor(), new TestCurrentUserService { PrestamistaId = empresa, EmpresaId = empresa })
                        .CrearAsync(new Prestatario { Dni = Dni, Nombre = "Laura", Apellido = "Rios" });
                }

                Assert.Equal(2, db.Prestatarios.Count(p => p.Dni == Dni));
                Assert.True(db.Prestamos.Any());
                Assert.Empty(DbInitializer.Initialize(db, seedDemoData: true));
            }
            finally
            {
                db.Database.EnsureDeleted();
            }
        }

        [PostgresFact]
        public void Migracion_ConvierteUnaBaseConLaClaveAnterior()
        {
            using var db = CrearContexto();
            try
            {
                db.Database.EnsureCreated();
                DbInitializer.SeedLookups(db);
                SembrarEmpresas(db);

                // Esquema anterior: PK = DNI, FK de un solo campo y Documentos sin columna de empresa.
                db.Database.ExecuteSqlRaw("ALTER TABLE \"Prestamos\" DROP CONSTRAINT \"FK_Prestamos_Prestatario\"");
                db.Database.ExecuteSqlRaw("ALTER TABLE \"Prestatarios\" DROP CONSTRAINT \"PK_Prestatarios\"");
                db.Database.ExecuteSqlRaw("ALTER TABLE \"Prestatarios\" ADD CONSTRAINT \"PK__Prestata__C035B8DCA646A7C1\" PRIMARY KEY (\"DNI\")");
                db.Database.ExecuteSqlRaw("ALTER TABLE \"Prestamos\" ADD CONSTRAINT \"FK_Prestamos_Prestatario\" FOREIGN KEY (\"DNI_Prestatario\") REFERENCES \"Prestatarios\" (\"DNI\")");
                db.Database.ExecuteSqlRaw("ALTER TABLE \"Documentos\" DROP COLUMN \"IdPrestamista\"");

                db.Prestatarios.Add(new Prestatario { Dni = Dni, IdPrestamista = 1, Nombre = "Laura", Apellido = "Rios", EsActivo = true, SaldoAFavor = 150 });
                db.SaveChanges();
                db.Prestamos.AddRange(NuevoPrestamo(1, 1), NuevoPrestamo(2, 2));
                db.SaveChanges();
                var sqlDocumentosHeredados =
                    "INSERT INTO \"Documentos\" (\"EntidadTipo\", \"EntidadId\", \"TipoDocumento\", \"NombreOriginal\", \"RutaStorage\", \"ContentType\", \"FechaSubida\", \"SubidoPor\", \"Activo\") VALUES " +
                    $"('prestatario', {Dni}, 'identidad', 'dni.pdf', 'a', 'application/pdf', now(), 1, true), ('prestamo', 2, 'pagare', 'p.pdf', 'b', 'application/pdf', now(), 2, true)";
                db.Database.ExecuteSqlRaw(sqlDocumentosHeredados);
                db.ChangeTracker.Clear();

                var cambios = DbInitializer.Initialize(db, seedDemoData: false);

                Assert.Contains(cambios, c => c.Contains("copias de clientes creadas: 1"));
                Assert.Equal(2, db.Database.SqlQueryRaw<int>(
                    "SELECT COUNT(*)::int AS \"Value\" FROM information_schema.key_column_usage WHERE table_name = 'Prestatarios' AND constraint_name = 'PK_Prestatarios'").Single());
                Assert.Equal(2, db.Database.SqlQueryRaw<int>(
                    "SELECT COUNT(*)::int AS \"Value\" FROM information_schema.key_column_usage WHERE table_name = 'Prestamos' AND constraint_name = 'FK_Prestamos_Prestatario'").Single());
                Assert.Equal(new[] { 1, 2 }, db.Prestatarios.Where(p => p.Dni == Dni).OrderBy(p => p.IdPrestamista).Select(p => p.IdPrestamista).ToArray());
                Assert.Equal(new int?[] { 1, 2 }, db.Documentos.OrderBy(d => d.IdDocumento).Select(d => d.IdPrestamista).ToArray());
                Assert.DoesNotContain(DbInitializer.Initialize(db, seedDemoData: false), c => c.Contains("migrada"));
            }
            finally
            {
                db.Database.EnsureDeleted();
            }
        }
    }
}
