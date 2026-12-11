using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PrestaPro.Controllers;
using PrestaPro.Core;
using PrestaPro.Data;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Interfaces;
using Xunit;

namespace PrestaPro.Tests
{
    public class SecurityHardeningTests
    {
        private const int DniCliente = 30000010;
        private const string SecretoWebhook = "secreto-de-prueba";

        private static PrestaProContext CrearContexto() =>
            new(new DbContextOptionsBuilder<PrestaProContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);

        private static async Task SembrarCuotaAsync(PrestaProContext db, int tenantId = 1, int idPrestamo = 10, int idCuota = 100, decimal monto = 8000m)
        {
            var dni = 30000000 + idPrestamo;
            db.Prestatarios.Add(new Prestatario { Dni = dni, Nombre = "Ana", Apellido = "Lopez", Telefono = "1144445555", IdPrestamista = tenantId, EsActivo = true });
            db.Prestamos.Add(new Prestamo
            {
                IdPrestamo = idPrestamo,
                IdPrestamista = tenantId,
                DniPrestatario = dni,
                MontoOtorgado = monto,
                SaldoRestante = monto,
                CantidadCtas = 1,
                IdEstado = 1,
                FechaOtorgamiento = DateTime.Today.AddDays(-5),
                Fec1erVto = DateTime.Today.AddDays(25),
                IdSistAmortizacion = 1,
                TasaInteres = 10,
                Moneda = "ARS"
            });
            db.Cuotas.Add(new Cuota { IdCuota = idCuota, IdPrestamo = idPrestamo, NroCuota = 1, Monto = monto, SaldoPendiente = monto, Interes = 800, FecVto = DateTime.Today.AddDays(25), IdEstado = 1 });
            db.MediosDePagos.Add(new MediosDePago { IdMedioPago = 2, Descripcion = "Transferencia", Moneda = "ARS" });
            await db.SaveChangesAsync();
        }

        private static object? LeerPropiedad(object? objeto, string nombre) => objeto?.GetType().GetProperty(nombre)?.GetValue(objeto);

        // ---------------------------------------------------------------- Webhook de pagos

        private static CheckoutController CrearControladorWebhook(PrestaProContext db, string? secreto, string cuerpo, string? firma)
        {
            var controller = new CheckoutController(new CheckoutService(db), new PlatformSettings { PaymentsWebhookSecret = secreto });
            var http = new DefaultHttpContext();
            http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(cuerpo));
            if (firma != null) http.Request.Headers[WebhookSignature.HeaderName] = firma;
            controller.ControllerContext = new ControllerContext { HttpContext = http };
            return controller;
        }

        [Fact]
        public void WebhookSignature_ValidaHmacYRechazaCuerposAlterados()
        {
            var cuerpo = "{\"externalReference\":\"CUOTA-1-1\",\"amount\":100}";
            var firma = WebhookSignature.Compute(cuerpo, SecretoWebhook);

            Assert.StartsWith("sha256=", firma);
            Assert.True(WebhookSignature.IsValid(cuerpo, firma, SecretoWebhook));
            Assert.True(WebhookSignature.IsValid(cuerpo, firma.ToUpperInvariant(), SecretoWebhook));
            Assert.False(WebhookSignature.IsValid(cuerpo.Replace("100", "1"), firma, SecretoWebhook));
            Assert.False(WebhookSignature.IsValid(cuerpo, firma, "otro-secreto"));
            Assert.False(WebhookSignature.IsValid(cuerpo, null, SecretoWebhook));
        }

        [Fact]
        public async Task WebhookCheckout_SinSecretoConfigurado_QuedaDeshabilitado()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);

            var controller = CrearControladorWebhook(db, null, "{\"externalReference\":\"CUOTA-100-1\",\"amount\":1}", null);
            var result = await controller.ProcessWebhook(CancellationToken.None);

            var status = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(503, status.StatusCode);
            Assert.Empty(db.Pagos);
        }

        [Fact]
        public async Task WebhookCheckout_FirmaInvalida_NoModificaLaCuota()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);
            var cuerpo = "{\"externalReference\":\"CUOTA-100-1\",\"amount\":1,\"status\":\"approved\"}";

            var controller = CrearControladorWebhook(db, SecretoWebhook, cuerpo, WebhookSignature.Compute(cuerpo, "otro-secreto"));
            var result = await controller.ProcessWebhook(CancellationToken.None);

            Assert.IsType<UnauthorizedObjectResult>(result.Result);
            var cuota = await db.Cuotas.FindAsync(100);
            Assert.Equal(1, cuota!.IdEstado);
            Assert.Equal(8000m, cuota.SaldoPendiente);
            Assert.Empty(db.Pagos);
        }

        [Fact]
        public async Task WebhookCheckout_MontoParcial_NoSaldaLaCuotaCompleta()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);
            var cuerpo = "{\"externalReference\":\"CUOTA-100-1\",\"amount\":1,\"status\":\"approved\"}";

            var controller = CrearControladorWebhook(db, SecretoWebhook, cuerpo, WebhookSignature.Compute(cuerpo, SecretoWebhook));
            var result = await controller.ProcessWebhook(CancellationToken.None);

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.True(Assert.IsType<WebhookProcessResultDTO>(ok.Value).Success);
            var cuota = await db.Cuotas.FindAsync(100);
            Assert.Equal(1, cuota!.IdEstado);
            Assert.Equal(7999m, cuota.SaldoPendiente);
            Assert.Single(db.Pagos);
        }

        [Fact]
        public async Task WebhookCheckout_NotificacionDuplicada_NoRegistraDosPagos()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);
            var service = new CheckoutService(db);
            var payload = new WebhookPaymentPayloadDTO { ExternalReference = "CUOTA-100-777", Amount = 3000, Status = "approved" };

            var primero = await service.ProcessWebhook(payload);
            var segundo = await service.ProcessWebhook(payload);

            Assert.True(primero.Success);
            Assert.True(segundo.Success);
            Assert.Single(db.Pagos);
            Assert.Single(db.CajaMovimientos);
            Assert.Equal(5000m, (await db.Cuotas.FindAsync(100))!.SaldoPendiente);
        }

        [Fact]
        public async Task WebhookCheckout_PagoNoAprobadoOMontoInvalido_SeIgnora()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);
            var service = new CheckoutService(db);

            var rechazado = await service.ProcessWebhook(new WebhookPaymentPayloadDTO { ExternalReference = "CUOTA-100-1", Amount = 8000, Status = "rejected" });
            var negativo = await service.ProcessWebhook(new WebhookPaymentPayloadDTO { ExternalReference = "CUOTA-100-2", Amount = -500, Status = "approved" });

            Assert.False(rechazado.Success);
            Assert.False(negativo.Success);
            Assert.Empty(db.Pagos);
        }

        [Fact]
        public async Task PagoOnline_CuotaDeOtraEmpresa_NoSeProcesa()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db, tenantId: 2);

            var result = await new PagoOnlineService(db).ProcesarPagoOnlineAsync(100, 8000, "MercadoPago", "SIM-1", tenantId: 1);

            Assert.False(result.Exitoso);
            Assert.Empty(db.Pagos);
            Assert.Equal(8000m, (await db.Cuotas.FindAsync(100))!.SaldoPendiente);
        }

        [Fact]
        public async Task PagoOnline_Excedente_SeAcreditaComoSaldoAFavor()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);

            var result = await new PagoOnlineService(db).ProcesarPagoOnlineAsync(100, 8500, "MercadoPago", "EXT-1");

            Assert.True(result.Exitoso);
            Assert.Equal("Saldada", result.EstadoCuotaResultante);
            var pago = await db.Pagos.SingleAsync();
            Assert.Equal(500m, pago.SaldoAFavorGenerado);
            Assert.Equal(800m, pago.MontoInteres);
            Assert.Equal(7200m, pago.MontoCapital);
            Assert.Equal(500m, (await db.Prestatarios.FindAsync(1, DniCliente))!.SaldoAFavor);
            Assert.Equal(2, (await db.Prestamos.FindAsync(10))!.IdEstado);
        }

        // ---------------------------------------------------------------- Portal de clientes (OTP)

        [Fact]
        public async Task PortalLogin_SinOtpOConCodigoMaestro_EsRechazado()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);
            var portal = new PortalService(db, new MemoryCache(new MemoryCacheOptions()));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => portal.LoginAsync(new PortalLoginRequestDTO { Dni = DniCliente }));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => portal.LoginAsync(new PortalLoginRequestDTO { Dni = DniCliente, CodigoOtp = "1234" }));
            Assert.False(await portal.VerifyOtpAsync(new PortalVerifyOtpDTO { Dni = DniCliente, CodigoOtp = "1234" }));
        }

        [Fact]
        public async Task PortalLogin_ConOtpValido_DevuelveResumenYConsumeElCodigo()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);
            var portal = new PortalService(db, new MemoryCache(new MemoryCacheOptions()));

            var otp = (await portal.RequestOtpAsync(new PortalRequestOtpDTO { Dni = DniCliente }, modoDemo: true))!;
            Assert.Matches("^[0-9]{6}$", otp);

            var resumen = await portal.LoginAsync(new PortalLoginRequestDTO { Dni = DniCliente, CodigoOtp = otp });
            Assert.Equal("Ana", resumen.Nombre);
            Assert.Single(resumen.Prestamos);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => portal.LoginAsync(new PortalLoginRequestDTO { Dni = DniCliente, CodigoOtp = otp }));
            Assert.DoesNotContain(db.NotificacionLogs, n => (n.Mensaje ?? string.Empty).Contains(otp));
        }

        [Fact]
        public async Task PortalOtp_SeInvalidaTrasCincoIntentosFallidos()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);
            var portal = new PortalService(db, new MemoryCache(new MemoryCacheOptions()));

            var otp = (await portal.RequestOtpAsync(new PortalRequestOtpDTO { Dni = DniCliente }, modoDemo: true))!;
            var incorrecto = otp == "000000" ? "111111" : "000000";
            for (var i = 0; i < 5; i++)
            {
                Assert.False(await portal.VerifyOtpAsync(new PortalVerifyOtpDTO { Dni = DniCliente, CodigoOtp = incorrecto }));
            }

            Assert.False(await portal.VerifyOtpAsync(new PortalVerifyOtpDTO { Dni = DniCliente, CodigoOtp = otp }));
        }

        [Theory]
        [InlineData("5")]
        [InlineData("a")]
        [InlineData("1199999999")]
        public async Task PortalOtp_TelefonoQueNoCoincide_NoPermiteEludirLaVerificacion(string telefono)
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);
            var portal = new PortalService(db, new MemoryCache(new MemoryCacheOptions()));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => portal.RequestOtpAsync(new PortalRequestOtpDTO { Dni = DniCliente, Telefono = telefono }));
        }

        [Fact]
        public async Task PortalOtp_TelefonoConPrefijoInternacional_EsAceptado()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);
            var portal = new PortalService(db, new MemoryCache(new MemoryCacheOptions()));

            var otp = await portal.RequestOtpAsync(new PortalRequestOtpDTO { Dni = DniCliente, Telefono = "+54 9 11 4444-5555" }, modoDemo: true);

            Assert.False(string.IsNullOrEmpty(otp));
        }

        [Fact]
        public async Task PortalController_RequestOtp_SoloExponeElCodigoEnModoDemo()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db);
            var cache = new MemoryCache(new MemoryCacheOptions());

            var produccion = new PortalController(new PortalService(db, cache), new PlatformSettings { DemoMode = false });
            var demo = new PortalController(new PortalService(db, cache), new PlatformSettings { DemoMode = true });

            var respuestaProduccion = Assert.IsType<OkObjectResult>(await produccion.RequestOtp(new PortalRequestOtpDTO { Dni = DniCliente }, default));
            var respuestaDemo = Assert.IsType<OkObjectResult>(await demo.RequestOtp(new PortalRequestOtpDTO { Dni = DniCliente }, default));

            Assert.Null(LeerPropiedad(respuestaProduccion.Value, "demoOtp"));
            Assert.NotNull(LeerPropiedad(respuestaDemo.Value, "demoOtp"));
        }

        // ---------------------------------------------------------------- Equipo y roles

        private static PrestamistaService CrearPrestamistaService(PrestaProContext db)
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "clave-de-pruebas-con-mas-de-32-caracteres!!",
                    ["Jwt:Issuer"] = "PrestaPro",
                    ["Jwt:Audience"] = "PrestaProFront"
                })
                .Build();
            return new PrestamistaService(db, new HttpContextAccessor(), Mock.Of<IMapper>(), Mock.Of<IEmailService>(), new JwtTokenGenerator(config));
        }

        private static CrearMiembroEquipoRequestDTO NuevoMiembro(string rol, string usuario = "nuevo") => new()
        {
            Nombre = "Nuevo",
            Apellido = "Usuario",
            Usuario = usuario,
            Correo = $"{usuario}@test.com",
            Contrasenia = "Password123",
            Rol = rol
        };

        [Theory]
        [InlineData("SuperAdmin")]
        [InlineData("superadmin")]
        [InlineData("Root")]
        public async Task CrearMiembroEquipo_RolNoPermitido_EsRechazado(string rol)
        {
            using var db = CrearContexto();
            var service = CrearPrestamistaService(db);

            await Assert.ThrowsAsync<ArgumentException>(() => service.CrearMiembroEquipoAsync(1, "Admin", NuevoMiembro(rol)));
            Assert.Empty(db.Prestamistas);
        }

        [Fact]
        public async Task CrearMiembroEquipo_SupervisorNoPuedeCrearAdministradores()
        {
            using var db = CrearContexto();
            var service = CrearPrestamistaService(db);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CrearMiembroEquipoAsync(1, "Supervisor", NuevoMiembro("Admin")));
            Assert.Empty(db.Prestamistas);
        }

        [Fact]
        public async Task CrearMiembroEquipo_NormalizaElRolYLoAsociaALaEmpresa()
        {
            using var db = CrearContexto();
            var service = CrearPrestamistaService(db);

            var miembro = await service.CrearMiembroEquipoAsync(1, "Supervisor", NuevoMiembro("cobrador"));

            Assert.Equal("Cobrador", miembro.Rol);
            Assert.Equal(1, (await db.Prestamistas.FindAsync(miembro.Id))!.EmpresaId);
        }

        [Fact]
        public async Task ToggleEstadoMiembro_SupervisorNoPuedeDesactivarAdministradores()
        {
            using var db = CrearContexto();
            db.Prestamistas.AddRange(
                new Prestamista { Id = 1, Nombre = "Dueño", Apellido = "X", Usuario = "owner", ContraseniaHash = "h", Rol = "Admin", EmpresaId = 1 },
                new Prestamista { Id = 2, Nombre = "Otro", Apellido = "Admin", Usuario = "admin2", ContraseniaHash = "h", Rol = "Admin", EmpresaId = 1 });
            await db.SaveChangesAsync();
            var service = CrearPrestamistaService(db);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ToggleEstadoMiembroEquipoAsync(2, 1, "Supervisor"));
            Assert.True((await db.Prestamistas.FindAsync(2))!.EsActivo);

            Assert.True(await service.ToggleEstadoMiembroEquipoAsync(2, 1, "Admin"));
            Assert.False((await db.Prestamistas.FindAsync(2))!.EsActivo);
        }

        // ---------------------------------------------------------------- Auditoría multi-tenant

        private static async Task<PrestaProContext> CrearContextoConAuditoriaAsync()
        {
            var db = CrearContexto();
            db.Prestamistas.AddRange(
                new Prestamista { Id = 1, Nombre = "A", Apellido = "A", Usuario = "a", ContraseniaHash = "h", EmpresaId = 1 },
                new Prestamista { Id = 2, Nombre = "B", Apellido = "B", Usuario = "b", ContraseniaHash = "h", EmpresaId = 1, Rol = "Cobrador" },
                new Prestamista { Id = 3, Nombre = "C", Apellido = "C", Usuario = "c", ContraseniaHash = "h", EmpresaId = 3 });
            db.AuditLogs.AddRange(
                new AuditLog { EntityName = "Prestamo", Action = "Added", UserId = "1", EntityId = "10", Timestamp = DateTime.UtcNow },
                new AuditLog { EntityName = "Pago", Action = "Added", UserId = "2", EntityId = "11", Timestamp = DateTime.UtcNow },
                new AuditLog { EntityName = "Prestatario", Action = "Added", UserId = "3", EntityId = "12", Timestamp = DateTime.UtcNow });
            await db.SaveChangesAsync();
            return db;
        }

        [Fact]
        public async Task Auditoria_SoloDevuelveRegistrosDeLaPropiaEmpresa()
        {
            using var db = await CrearContextoConAuditoriaAsync();
            var controller = new AuditController(db, new TestCurrentUserService { PrestamistaId = 1, EmpresaId = 1, Rol = "Admin" });

            var ok = Assert.IsType<OkObjectResult>(await controller.ObtenerLogs(1, 50, default));

            Assert.Equal(2, (int)LeerPropiedad(ok.Value, "total")!);
        }

        [Fact]
        public async Task Auditoria_CobradorNoTieneAcceso()
        {
            using var db = await CrearContextoConAuditoriaAsync();
            var controller = new AuditController(db, new TestCurrentUserService { PrestamistaId = 2, EmpresaId = 1, Rol = "Cobrador" });

            var result = Assert.IsType<ObjectResult>(await controller.ObtenerLogs(1, 50, default));

            Assert.Equal(403, result.StatusCode);
        }

        // ---------------------------------------------------------------- Idempotencia

        private static (IdempotencyMiddleware Middleware, ServiceProvider Provider, Func<int> Ejecuciones) CrearMiddlewareIdempotencia()
        {
            var nombreDb = Guid.NewGuid().ToString();
            var provider = new ServiceCollection()
                .AddDbContext<PrestaProContext>(o => o.UseInMemoryDatabase(nombreDb))
                .BuildServiceProvider();

            var ejecuciones = 0;
            var middleware = new IdempotencyMiddleware(async ctx =>
            {
                ejecuciones++;
                ctx.Response.StatusCode = StatusCodes.Status200OK;
                ctx.Response.ContentType = "application/json";
                await ctx.Response.WriteAsync($"{{\"ejecucion\":{ejecuciones}}}");
            }, NullLogger<IdempotencyMiddleware>.Instance);

            return (middleware, provider, () => ejecuciones);
        }

        private static DefaultHttpContext CrearSolicitud(IServiceProvider provider, string? userId, string clave, string cuerpo)
        {
            var ctx = new DefaultHttpContext { RequestServices = provider };
            ctx.Request.Method = "POST";
            ctx.Request.Path = "/api/payments";
            ctx.Request.Headers[IdempotencyMiddleware.HeaderName] = clave;
            ctx.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(cuerpo));
            ctx.Response.Body = new MemoryStream();
            if (userId != null)
            {
                ctx.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "Test"));
            }
            return ctx;
        }

        private static async Task<string> LeerRespuestaAsync(HttpContext ctx)
        {
            ctx.Response.Body.Position = 0;
            return await new StreamReader(ctx.Response.Body).ReadToEndAsync();
        }

        [Fact]
        public async Task Idempotencia_ReintentoDelMismoUsuario_NoReejecutaLaOperacion()
        {
            var (middleware, provider, ejecuciones) = CrearMiddlewareIdempotencia();

            var primero = CrearSolicitud(provider, "7", "clave-1", "{\"monto\":100}");
            await middleware.InvokeAsync(primero, provider);
            var segundo = CrearSolicitud(provider, "7", "clave-1", "{\"monto\":100}");
            await middleware.InvokeAsync(segundo, provider);

            Assert.Equal(1, ejecuciones());
            Assert.Equal("true", segundo.Response.Headers["X-Idempotent-Replay"].ToString());
            Assert.Equal(await LeerRespuestaAsync(primero), await LeerRespuestaAsync(segundo));
        }

        [Fact]
        public async Task Idempotencia_NoSeComparteEntreUsuariosNiAplicaASolicitudesAnonimas()
        {
            var (middleware, provider, ejecuciones) = CrearMiddlewareIdempotencia();

            await middleware.InvokeAsync(CrearSolicitud(provider, "7", "clave-compartida", "{}"), provider);
            await middleware.InvokeAsync(CrearSolicitud(provider, "8", "clave-compartida", "{}"), provider);
            await middleware.InvokeAsync(CrearSolicitud(provider, null, "clave-compartida", "{}"), provider);
            await middleware.InvokeAsync(CrearSolicitud(provider, null, "clave-compartida", "{}"), provider);

            Assert.Equal(4, ejecuciones());
            using var scope = provider.CreateScope();
            Assert.Equal(2, scope.ServiceProvider.GetRequiredService<PrestaProContext>().IdempotencyRecords.Count());
        }

        [Fact]
        public async Task Idempotencia_MismaClaveConOtroCuerpo_Retorna422()
        {
            var (middleware, provider, ejecuciones) = CrearMiddlewareIdempotencia();

            await middleware.InvokeAsync(CrearSolicitud(provider, "7", "clave-2", "{\"monto\":100}"), provider);
            var alterado = CrearSolicitud(provider, "7", "clave-2", "{\"monto\":999}");
            await middleware.InvokeAsync(alterado, provider);

            Assert.Equal(422, alterado.Response.StatusCode);
            Assert.Equal(1, ejecuciones());
        }

        // ---------------------------------------------------------------- Inicialización segura

        [Fact]
        public void Inicializacion_SinModoDemo_NoCreaCuentasConCredencialesConocidas()
        {
            using var db = CrearContexto();

            DbInitializer.Initialize(db, seedDemoData: false);

            Assert.False(db.Prestamistas.Any(p => p.Usuario == "admin" || p.Usuario == "demo"));
            Assert.True(db.MediosDePagos.Any());
            Assert.True(db.EstadosCuotas.Any());
        }

        [Fact]
        public void EnsureSuperAdmin_SoloCreaElUsuarioDesdeConfiguracionExplicita()
        {
            using var db = CrearContexto();

            DbInitializer.EnsureSuperAdmin(db, null, null);
            Assert.Empty(db.Prestamistas);

            DbInitializer.EnsureSuperAdmin(db, "plataforma", "Password123!");
            var superAdmin = Assert.Single(db.Prestamistas);
            Assert.Equal("SuperAdmin", superAdmin.Rol);
            Assert.True(PasswordHasher.Verify("Password123!", superAdmin.ContraseniaHash));
        }

        // ---------------------------------------------------------------- Restauración de backups

        private static BackupController CrearBackupController(PrestaProContext db, int tenantId)
        {
            return new BackupController(db, new TestCurrentUserService { PrestamistaId = tenantId, EmpresaId = tenantId, Rol = "Admin" })
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
        }

        private static IFormFile ArchivoJson(object contenido)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(contenido);
            return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", "backup.json");
        }

        [Fact]
        public async Task RestaurarBackup_ConPagosSobreCuotasAjenas_EsRechazado()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db, tenantId: 2);

            var archivo = ArchivoJson(new
            {
                meta = new { version = "PrestaPro 2.0 Enterprise Backup" },
                pagos = new[] { new { IdPago = 1, IdCuota = 100, Monto = 8000, Estado = "Aprobado", IdMedioPago = 2, FecPago = DateTime.Today } }
            });

            var result = await CrearBackupController(db, tenantId: 1).RestoreBackup(archivo, default);

            Assert.IsType<BadRequestObjectResult>(result);
            Assert.Empty(db.Pagos);
            Assert.Equal(8000m, (await db.Cuotas.FindAsync(100))!.SaldoPendiente);
        }

        [Fact]
        public async Task RestaurarBackup_GeneraNuevosIdentificadoresSinTocarOtrasEmpresas()
        {
            using var db = CrearContexto();
            await SembrarCuotaAsync(db, tenantId: 2, idPrestamo: 10, idCuota: 100);

            var archivo = ArchivoJson(new
            {
                meta = new { version = "PrestaPro 2.0 Enterprise Backup" },
                prestatarios = new[] { new { Dni = 41000000, Nombre = "Beto", Apellido = "Paz", IdPrestamista = 1, EsActivo = true } },
                prestamos = new[] { new { IdPrestamo = 10, IdPrestamista = 1, DniPrestatario = 41000000, MontoOtorgado = 5000, SaldoRestante = 5000, CantidadCtas = 1, IdEstado = 1, IdSistAmortizacion = 1, TasaInteres = 5, FechaOtorgamiento = DateTime.Today, Fec1erVto = DateTime.Today.AddMonths(1), Moneda = "ARS" } },
                cuotas = new[] { new { IdCuota = 100, IdPrestamo = 10, NroCuota = 1, Monto = 5000, SaldoPendiente = 5000, Interes = 250, IdEstado = 1, FecVto = DateTime.Today.AddMonths(1) } }
            });

            var result = await CrearBackupController(db, tenantId: 1).RestoreBackup(archivo, default);

            Assert.IsType<OkObjectResult>(result);
            var prestamoAjeno = await db.Prestamos.SingleAsync(p => p.IdPrestamo == 10);
            Assert.Equal(2, prestamoAjeno.IdPrestamista);
            Assert.Equal(8000m, (await db.Cuotas.FindAsync(100))!.SaldoPendiente);

            var restaurado = await db.Prestamos.SingleAsync(p => p.IdPrestamista == 1);
            Assert.NotEqual(10, restaurado.IdPrestamo);
            var cuotaRestaurada = await db.Cuotas.SingleAsync(c => c.IdPrestamo == restaurado.IdPrestamo);
            Assert.NotEqual(100, cuotaRestaurada.IdCuota);
            Assert.Equal(5000m, cuotaRestaurada.SaldoPendiente);
        }
        // ---------------------------------------------------------------- Refresh tokens

        private static async Task<(PrestaProContext Db, PrestamistaService Service)> CrearEscenarioSesionAsync()
        {
            var db = CrearContexto();
            db.Prestamistas.Add(new Prestamista { Id = 1, Nombre = "Ana", Apellido = "Paz", Usuario = "ana", ContraseniaHash = PasswordHasher.Hash("Password123"), EmpresaId = 1 });
            await db.SaveChangesAsync();
            return (db, CrearPrestamistaService(db));
        }

        [Fact]
        public async Task RefreshToken_SeGuardaHasheado_YLaReutilizacionRevocaTodasLasSesiones()
        {
            var (db, service) = await CrearEscenarioSesionAsync();
            using (db)
            {
                var login = await service.LoginConTokensAsync("ana", "Password123");
                Assert.NotNull(login);
                var guardado = await db.RefreshTokens.SingleAsync();
                Assert.NotEqual(login!.RefreshToken, guardado.Token);
                Assert.Equal(PasswordHasher.HashToken(login.RefreshToken), guardado.Token);

                var renovado = await service.RefreshTokenAsync(login.RefreshToken);
                Assert.NotNull(renovado);
                Assert.NotEqual(login.RefreshToken, renovado!.RefreshToken);

                Assert.Null(await service.RefreshTokenAsync(login.RefreshToken));
                Assert.Null(await service.RefreshTokenAsync(renovado.RefreshToken));
                Assert.All(await db.RefreshTokens.ToListAsync(), t => Assert.NotNull(t.RevokedAt));
            }
        }

        [Fact]
        public async Task RevokeToken_SoloPermiteRevocarSesionesPropias()
        {
            var (db, service) = await CrearEscenarioSesionAsync();
            using (db)
            {
                var login = await service.LoginConTokensAsync("ana", "Password123");

                Assert.False(await service.RevokeTokenAsync(login!.RefreshToken, prestamistaId: 99));
                Assert.True(await service.RevokeTokenAsync(login.RefreshToken, prestamistaId: 1));
                Assert.Null(await service.RefreshTokenAsync(login.RefreshToken));
            }
        }
    }
}
