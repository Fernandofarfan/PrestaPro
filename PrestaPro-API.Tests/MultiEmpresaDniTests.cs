using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using PrestaPro.Data;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Interfaces;
using PrestaPro.Storage;
using Xunit;

namespace PrestaPro.Tests
{
    public class MultiEmpresaDniTests
    {
        private const int Dni = 30111222;

        private sealed class EmailCapturado : IEmailService
        {
            public List<(string Para, string Codigo)> Enviados { get; } = new();

            public Task SendEmailAsync(string to, string subject, string body)
            {
                Enviados.Add((to, Regex.Match(body, "<strong>([0-9]{6})</strong>").Groups[1].Value));
                return Task.CompletedTask;
            }
        }

        private static (PrestaProContext Db, SqliteConnection Conexion) CrearBaseSqlite()
        {
            var conexion = new SqliteConnection("DataSource=:memory:");
            conexion.Open();
            var db = new PrestaProContext(new DbContextOptionsBuilder<PrestaProContext>().UseSqlite(conexion).Options);
            db.Database.EnsureCreated();
            DbInitializer.SeedLookups(db);
            return (db, conexion);
        }

        private static void SembrarEmpresas(PrestaProContext db, params (int Id, string Nombre)[] empresas)
        {
            foreach (var (id, nombre) in empresas)
            {
                db.Prestamistas.Add(new Prestamista { Id = id, Nombre = nombre, Apellido = "SA", NombreFantasia = nombre, Usuario = $"empresa{id}", ContraseniaHash = "h", EmpresaId = id });
            }
            db.SaveChanges();
        }

        private static void SembrarCliente(PrestaProContext db, int empresa, string correo, int idPrestamo, decimal monto)
        {
            db.Prestatarios.Add(new Prestatario { Dni = Dni, IdPrestamista = empresa, Nombre = "Laura", Apellido = "Rios", Telefono = "1144445555", Correo = correo, EsActivo = true });
            db.Prestamos.Add(new Prestamo
            {
                IdPrestamo = idPrestamo,
                IdPrestamista = empresa,
                DniPrestatario = Dni,
                MontoOtorgado = monto,
                SaldoRestante = monto,
                CantidadCtas = 1,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today,
                Fec1erVto = DateTime.Today.AddMonths(1),
                IdSistAmortizacion = 1,
                TasaInteres = 5,
                Moneda = "ARS"
            });
            db.SaveChanges();
        }

        private static PrestatarioService ServicioPrestatarios(PrestaProContext db, int empresa) =>
            new(db, new HttpContextAccessor(), new TestCurrentUserService { PrestamistaId = empresa, EmpresaId = empresa, Rol = "Admin" });

        [Fact]
        public async Task MismoDni_SePuedeRegistrarEnDosEmpresas_PeroNoDosVecesEnLaMisma()
        {
            var (db, conexion) = CrearBaseSqlite();
            using (conexion)
            using (db)
            {
                SembrarEmpresas(db, (1, "Financiera Norte"), (2, "Financiera Sur"));

                await ServicioPrestatarios(db, 1).CrearAsync(new Prestatario { Dni = Dni, Nombre = "Laura", Apellido = "Rios" });
                await ServicioPrestatarios(db, 2).CrearAsync(new Prestatario { Dni = Dni, Nombre = "Laura", Apellido = "Rios" });

                await Assert.ThrowsAsync<ArgumentException>(() =>
                    ServicioPrestatarios(db, 1).CrearAsync(new Prestatario { Dni = Dni, Nombre = "Laura", Apellido = "Rios" }));
                Assert.Equal(new[] { 1, 2 }, db.Prestatarios.Where(p => p.Dni == Dni).Select(p => p.IdPrestamista).OrderBy(x => x).ToArray());
            }
        }

        [Fact]
        public async Task CrearPrestatario_IgnoraLaEmpresaEnviadaPorElCliente()
        {
            var (db, conexion) = CrearBaseSqlite();
            using (conexion)
            using (db)
            {
                SembrarEmpresas(db, (1, "Financiera Norte"), (2, "Financiera Sur"));

                await ServicioPrestatarios(db, 1).CrearAsync(new Prestatario { Dni = Dni, IdPrestamista = 2, Nombre = "Laura", Apellido = "Rios" });

                Assert.Equal(1, db.Prestatarios.Single(p => p.Dni == Dni).IdPrestamista);
            }
        }

        [Fact]
        public async Task Portal_CadaCodigoSoloHabilitaLasEmpresasDeSuCanal()
        {
            var (db, conexion) = CrearBaseSqlite();
            using (conexion)
            using (db)
            {
                SembrarEmpresas(db, (1, "Financiera Norte"), (2, "Financiera Sur"), (3, "Empresa Maliciosa"));
                SembrarCliente(db, 1, "laura@mail.com", 101, 10000);
                SembrarCliente(db, 2, "LAURA@mail.com ", 102, 20000);
                SembrarCliente(db, 3, "atacante@evil.com", 103, 1);

                var email = new EmailCapturado();
                var portal = new PortalService(db, new MemoryCache(new MemoryCacheOptions()), email);

                Assert.Null(await portal.RequestOtpAsync(new PortalRequestOtpDTO { Dni = Dni }));
                Assert.Equal(2, email.Enviados.Count);
                var codigoAtacante = email.Enviados.Single(e => e.Para == "atacante@evil.com").Codigo;

                var vistaAtacante = await portal.LoginAsync(new PortalLoginRequestDTO { Dni = Dni, CodigoOtp = codigoAtacante });
                Assert.Equal(new[] { 103 }, vistaAtacante.Prestamos.Select(p => p.IdPrestamo).ToArray());
                Assert.Equal(new[] { "Empresa Maliciosa" }, vistaAtacante.Financieras.Select(f => f.Nombre).ToArray());

                email.Enviados.Clear();
                await portal.RequestOtpAsync(new PortalRequestOtpDTO { Dni = Dni });
                var codigoCliente = email.Enviados.Single(e => e.Para.Trim().ToLowerInvariant() == "laura@mail.com").Codigo;

                var vistaCliente = await portal.LoginAsync(new PortalLoginRequestDTO { Dni = Dni, CodigoOtp = codigoCliente });
                Assert.Equal(new[] { 101, 102 }, vistaCliente.Prestamos.Select(p => p.IdPrestamo).OrderBy(x => x).ToArray());
                Assert.Contains(vistaCliente.Prestamos, p => p.Financiera == "Financiera Norte");
                Assert.Contains(vistaCliente.Prestamos, p => p.Financiera == "Financiera Sur");
                Assert.Equal(new[] { "Financiera Norte", "Financiera Sur" }, vistaCliente.Financieras.Select(f => f.Nombre).ToArray());
                Assert.False(string.IsNullOrEmpty(vistaCliente.TokenSesion));
            }
        }

        [Fact]
        public async Task Portal_RenovacionRequiereSesionYUnaFinancieraHabilitada()
        {
            var (db, conexion) = CrearBaseSqlite();
            using (conexion)
            using (db)
            {
                SembrarEmpresas(db, (1, "Financiera Norte"), (2, "Financiera Sur"), (3, "Otra"));
                SembrarCliente(db, 1, "laura@mail.com", 101, 10000);
                SembrarCliente(db, 2, "laura@mail.com", 102, 20000);
                SembrarCliente(db, 3, "otra@mail.com", 103, 5000);
                var email = new EmailCapturado();
                var portal = new PortalService(db, new MemoryCache(new MemoryCacheOptions()), email);
                var solicitud = new SolicitarRenovacionDTO { Dni = Dni, MontoSolicitado = 50000, CantidadCuotasSugeridas = 6 };

                await Assert.ThrowsAsync<UnauthorizedAccessException>(() => portal.SolicitarRenovacionAsync(solicitud));

                await portal.RequestOtpAsync(new PortalRequestOtpDTO { Dni = Dni });
                var sesion = await portal.LoginAsync(new PortalLoginRequestDTO { Dni = Dni, CodigoOtp = email.Enviados.Single(e => e.Para == "laura@mail.com").Codigo });
                solicitud.TokenSesion = sesion.TokenSesion;

                await Assert.ThrowsAsync<ArgumentException>(() => portal.SolicitarRenovacionAsync(solicitud));

                solicitud.IdPrestamista = 3;
                await Assert.ThrowsAsync<UnauthorizedAccessException>(() => portal.SolicitarRenovacionAsync(solicitud));

                solicitud.IdPrestamista = 2;
                Assert.True((await portal.SolicitarRenovacionAsync(solicitud)).Success);
                Assert.Single(db.NotificacionLogs.Where(n => n.TipoPlantilla == "SolicitudRenovacion" && n.IdPrestamista == 2));
            }
        }

        [Fact]
        public async Task Documentos_DeUnClienteCompartido_NoSonVisiblesDesdeOtraEmpresa()
        {
            var (db, conexion) = CrearBaseSqlite();
            using (conexion)
            using (db)
            {
                SembrarEmpresas(db, (1, "Financiera Norte"), (2, "Financiera Sur"));
                SembrarCliente(db, 1, "laura@mail.com", 101, 10000);
                SembrarCliente(db, 2, "laura@mail.com", 102, 20000);
                db.Documentos.Add(new Documento { IdPrestamista = 1, EntidadTipo = "prestatario", EntidadId = Dni, TipoDocumento = "identidad", NombreOriginal = "dni.pdf", RutaStorage = "1/prestatario/dni.pdf", ContentType = "application/pdf", SubidoPor = 1, Activo = true });
                db.SaveChanges();
                var idDocumento = db.Documentos.Single().IdDocumento;

                var storage = new Mock<IFileStorage>();
                storage.Setup(s => s.DescargarAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => new MemoryStream(new byte[] { 1 }));
                var duenia = new DocumentoService(db, storage.Object, new TestCurrentUserService { PrestamistaId = 1, EmpresaId = 1 });
                var otraEmpresa = new DocumentoService(db, storage.Object, new TestCurrentUserService { PrestamistaId = 2, EmpresaId = 2 });

                Assert.Single(await duenia.ListarAsync("prestatario", Dni));
                Assert.Empty(await otraEmpresa.ListarAsync("prestatario", Dni));
                await Assert.ThrowsAsync<KeyNotFoundException>(() => otraEmpresa.DescargarAsync(idDocumento));
                await Assert.ThrowsAsync<KeyNotFoundException>(() => otraEmpresa.EliminarAsync(idDocumento));
                Assert.True(db.Documentos.Any());
            }
        }

        [Fact]
        public void Migracion_ConvierteUnaBaseConLaClaveAnteriorSinPerderDatos()
        {
            var (db, conexion) = CrearBaseSqlite();
            using (conexion)
            using (db)
            {
                SembrarEmpresas(db, (1, "Financiera Norte"), (2, "Financiera Sur"));
                string Escalar(string sql) { using var c = conexion.CreateCommand(); c.CommandText = sql; return Convert.ToString(c.ExecuteScalar()) ?? ""; }
                void Ejecutar(string sql) { using var c = conexion.CreateCommand(); c.CommandText = sql; c.ExecuteNonQuery(); }

                // Recrear Prestatarios y Prestamos con la definición anterior: PK = DNI y FK de un solo campo.
                var ddlPrestatarios = Escalar("SELECT sql FROM sqlite_master WHERE name = 'Prestatarios'")
                    .Replace("CONSTRAINT \"PK_Prestatarios\" PRIMARY KEY (\"idPrestamista\", \"DNI\")", "CONSTRAINT \"PK__Prestata__C035B8DCA646A7C1\" PRIMARY KEY (\"DNI\")");
                var ddlPrestamos = Escalar("SELECT sql FROM sqlite_master WHERE name = 'Prestamos'")
                    .Replace("FOREIGN KEY (\"idPrestamista\", \"DNI_Prestatario\") REFERENCES \"Prestatarios\" (\"idPrestamista\", \"DNI\")", "FOREIGN KEY (\"DNI_Prestatario\") REFERENCES \"Prestatarios\" (\"DNI\")");
                Assert.Contains("PRIMARY KEY (\"DNI\")", ddlPrestatarios);
                Assert.Contains("REFERENCES \"Prestatarios\" (\"DNI\")", ddlPrestamos);
                Ejecutar("PRAGMA foreign_keys = OFF");
                Ejecutar("DROP TABLE Prestamos");
                Ejecutar("DROP TABLE Prestatarios");
                Ejecutar(ddlPrestatarios);
                Ejecutar(ddlPrestamos);
                Ejecutar("PRAGMA foreign_keys = ON");

                // Datos heredados: un préstamo de la empresa 2 apunta al cliente registrado por la empresa 1.
                db.Prestatarios.Add(new Prestatario { Dni = Dni, IdPrestamista = 1, Nombre = "Laura", Apellido = "Rios", EsActivo = true, SaldoAFavor = 150 });
                db.SaveChanges();
                foreach (var (id, empresa) in new[] { (1, 1), (2, 2) })
                {
                    db.Prestamos.Add(new Prestamo { IdPrestamo = id, IdPrestamista = empresa, DniPrestatario = Dni, MontoOtorgado = 1000, SaldoRestante = 1000, CantidadCtas = 1, IdEstado = 1, FechaOtorgamiento = DateTime.Today, Fec1erVto = DateTime.Today.AddMonths(1), IdSistAmortizacion = 1, TasaInteres = 5, Moneda = "ARS" });
                }
                db.Documentos.Add(new Documento { EntidadTipo = "prestatario", EntidadId = Dni, TipoDocumento = "identidad", NombreOriginal = "dni.pdf", RutaStorage = "a", ContentType = "application/pdf", SubidoPor = 1, Activo = true });
                db.Documentos.Add(new Documento { EntidadTipo = "prestamo", EntidadId = 2, TipoDocumento = "pagare", NombreOriginal = "p.pdf", RutaStorage = "b", ContentType = "application/pdf", SubidoPor = 2, Activo = true });
                db.SaveChanges();
                db.ChangeTracker.Clear();

                var cambios = MigracionPrestatariosMultiEmpresa.Ejecutar(db);

                Assert.Contains(cambios, c => c.Contains("copias de clientes creadas: 1"));
                Assert.Equal("2", Escalar("SELECT COUNT(*) FROM pragma_table_info('Prestatarios') WHERE pk > 0"));
                Assert.Equal("0", Escalar("SELECT COUNT(*) FROM pragma_foreign_key_check('Prestamos')"));

                db.ChangeTracker.Clear();
                var clientes = db.Prestatarios.Where(p => p.Dni == Dni).OrderBy(p => p.IdPrestamista).ToList();
                Assert.Equal(new[] { 1, 2 }, clientes.Select(c => c.IdPrestamista).ToArray());
                Assert.Equal(150m, clientes[0].SaldoAFavor);
                Assert.Equal(0m, clientes[1].SaldoAFavor);
                Assert.Equal(2, db.Prestamos.Include(p => p.DniPrestatarioNavigation).Single(p => p.IdPrestamo == 2).DniPrestatarioNavigation!.IdPrestamista);
                Assert.Equal(new int?[] { 1, 2 }, db.Documentos.OrderBy(d => d.IdDocumento).Select(d => d.IdPrestamista).ToArray());

                Assert.Empty(MigracionPrestatariosMultiEmpresa.Ejecutar(db));
            }
        }
    }
}
