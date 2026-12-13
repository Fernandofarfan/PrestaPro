using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PrestaPro.Core;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Interfaces;
using Xunit;

namespace PrestaPro.Tests
{
    /// <summary>
    /// Prueba del ciclo comercial SaaS: alta con período de prueba, vencimiento automático,
    /// modo solo lectura al vencer y bloqueo total al suspender.
    /// </summary>
    public class SuscripcionTests
    {
        private static PrestamistaService CrearServicio(PrestaProContext db, int trialDays = 14)
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "clave-de-pruebas-con-mas-de-32-caracteres!!",
                    ["Jwt:Issuer"] = "PrestaPro",
                    ["Jwt:Audience"] = "PrestaProFront"
                })
                .Build();
            // Réplica del mapeo de PrestamistaProfile (AutoMapper 16 ya no expone MapperConfiguration simple)
            var mockMapper = new Mock<IMapper>();
            mockMapper
                .Setup(m => m.Map<Prestamista>(It.IsAny<PrestamistaRegisterDto>()))
                .Returns((PrestamistaRegisterDto d) => new Prestamista
                {
                    Nombre = d.Nombre,
                    Apellido = d.Apellido,
                    Correo = d.Correo,
                    Usuario = d.Usuario,
                    EsActivo = true
                });
            var mapper = mockMapper.Object;
            return new PrestamistaService(
                db,
                new HttpContextAccessor(),
                mapper,
                Mock.Of<IEmailService>(),
                new JwtTokenGenerator(config),
                new PlatformSettings { DemoMode = false, TrialDays = trialDays });
        }

        private static PrestamistaRegisterDto NuevoRegistro(string usuario) => new()
        {
            Nombre = "Ana",
            Apellido = "Prueba",
            Correo = $"{usuario}@test.com",
            Usuario = usuario,
            Contrasenia = "Password123"
        };

        private static Prestamista NuevoTitular(int id, string estado, DateTime? vencimiento = null, string plan = "Starter") => new()
        {
            Id = id,
            Nombre = "Titular",
            Apellido = "Empresa",
            Usuario = $"titular{id}",
            Correo = $"titular{id}@test.com",
            ContraseniaHash = PasswordHasher.Hash("Password123"),
            EsActivo = true,
            Rol = "Admin",
            EmpresaId = id,
            PlanSuscripcion = plan,
            EstadoSuscripcion = estado,
            FechaVencimientoSuscripcion = vencimiento
        };

        // ---------------------------------------------------------- Alta self-service

        [Fact]
        public async Task Registrar_CreaCuentaEnPrueba_ConVencimientoA14Dias()
        {
            using var db = CrearContexto();
            var service = CrearServicio(db);

            var id = await service.RegistrarPrestamistaAsync(NuevoRegistro("nueva"));

            var empresa = await db.Prestamistas.FindAsync(id);
            Assert.NotNull(empresa);
            Assert.Equal("Starter", empresa.PlanSuscripcion);
            Assert.Equal("Prueba", empresa.EstadoSuscripcion);
            Assert.NotNull(empresa.FechaVencimientoSuscripcion);
            var dias = (empresa.FechaVencimientoSuscripcion!.Value - DateTime.UtcNow).TotalDays;
            Assert.InRange(dias, 13.5, 14.5);
        }

        [Fact]
        public async Task Registrar_ConTrialDeshabilitado_QuedaActivoSinVencimiento()
        {
            using var db = CrearContexto();
            var service = CrearServicio(db, trialDays: 0);

            var id = await service.RegistrarPrestamistaAsync(NuevoRegistro("onpremise"));

            var empresa = await db.Prestamistas.FindAsync(id);
            Assert.Equal("Activo", empresa!.EstadoSuscripcion);
            Assert.Null(empresa.FechaVencimientoSuscripcion);
        }

        [Fact]
        public async Task Login_DevuelveEstadoDeSuscripcionYDiasRestantes()
        {
            using var db = CrearContexto();
            var service = CrearServicio(db);
            var id = await service.RegistrarPrestamistaAsync(NuevoRegistro("contrial"));

            var auth = await service.LoginConTokensAsync("contrial", "Password123");

            Assert.NotNull(auth);
            Assert.Equal("Prueba", auth!.Prestamista.EstadoSuscripcion);
            Assert.Equal("Starter", auth.Prestamista.PlanSuscripcion);
            Assert.InRange(auth.Prestamista.DiasRestantesPrueba ?? 0, 13, 14);
            Assert.Equal(id, auth.Prestamista.Id);
        }

        [Fact]
        public async Task Login_DeMiembro_InformeLaSuscripcionDelTitular()
        {
            using var db = CrearContexto();
            db.Prestamistas.Add(NuevoTitular(1, "Activo", plan: "Enterprise"));
            db.Prestamistas.Add(new Prestamista
            {
                Id = 2,
                Nombre = "Cobrador",
                Apellido = "Dos",
                Usuario = "cobrador2",
                Correo = "cob@test.com",
                ContraseniaHash = PasswordHasher.Hash("Password123"),
                EsActivo = true,
                Rol = "Cobrador",
                EmpresaId = 1
            });
            await db.SaveChangesAsync();

            var service = CrearServicio(db);
            var auth = await service.LoginConTokensAsync("cobrador2", "Password123");

            Assert.NotNull(auth);
            Assert.Equal("Enterprise", auth!.Prestamista.PlanSuscripcion);
            Assert.Equal("Activo", auth.Prestamista.EstadoSuscripcion);
        }

        // ---------------------------------------------------------- Middleware de enforcement

        private static PrestaProContext CrearContexto() =>
            new(new DbContextOptionsBuilder<PrestaProContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);

        private sealed class ResultadoMiddleware
        {
            public int StatusCode;
            public bool NextInvocado;
            public string Body = string.Empty;
        }

        private static async Task<ResultadoMiddleware> InvocarMiddlewareAsync(
            string dbName,
            IEnumerable<Prestamista> semilla,
            string metodo,
            string path,
            int usuarioId = 1,
            int empresaId = 1,
            string rol = "Admin")
        {
            var services = new ServiceCollection()
                .AddLogging()
                .AddDbContext<PrestaProContext>(o => o.UseInMemoryDatabase(dbName))
                .BuildServiceProvider();

            using (var scope = services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<PrestaProContext>();
                db.Prestamistas.AddRange(semilla);
                await db.SaveChangesAsync();
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, usuarioId.ToString()),
                new("IdPrestamista", usuarioId.ToString()),
                new("EmpresaId", empresaId.ToString()),
                new(ClaimTypes.Role, rol)
            };
            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
            };
            httpContext.Request.Method = metodo;
            httpContext.Request.Path = path;
            httpContext.Response.Body = new MemoryStream();

            var resultado = new ResultadoMiddleware();
            RequestDelegate next = ctx =>
            {
                resultado.NextInvocado = true;
                ctx.Response.StatusCode = 200;
                return Task.CompletedTask;
            };

            var middleware = new SubscriptionEnforcementMiddleware(next, NullLogger<SubscriptionEnforcementMiddleware>.Instance);
            await middleware.InvokeAsync(httpContext, services);

            httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
            resultado.StatusCode = httpContext.Response.StatusCode;
            resultado.Body = await new StreamReader(httpContext.Response.Body).ReadToEndAsync();
            return resultado;
        }

        [Fact]
        public async Task Middleware_SuscripcionVencida_BloqueaEscrituraPeroPermiteLectura()
        {
            var dbName = Guid.NewGuid().ToString();
            var titular = NuevoTitular(1, "Vencido");

            var post = await InvocarMiddlewareAsync(dbName, new[] { titular }, "POST", "/api/loans");
            Assert.False(post.NextInvocado);
            Assert.Equal(403, post.StatusCode);
            Assert.Contains("SUSCRIPCION_VENCIDA", post.Body);

            var get = await InvocarMiddlewareAsync(dbName, new Prestamista[0], "GET", "/api/loans");
            Assert.True(get.NextInvocado);
        }

        [Fact]
        public async Task Middleware_SuscripcionVencida_PermiteActualizarPerfil()
        {
            var dbName = Guid.NewGuid().ToString();
            var resultado = await InvocarMiddlewareAsync(
                dbName,
                new[] { NuevoTitular(1, "Vencido") },
                "PUT",
                "/api/lenders/me");

            Assert.True(resultado.NextInvocado);
        }

        [Fact]
        public async Task Middleware_SuscripcionSuspendida_BloqueaTodo()
        {
            var dbName = Guid.NewGuid().ToString();
            var resultado = await InvocarMiddlewareAsync(
                dbName,
                new[] { NuevoTitular(1, "Suspendido") },
                "GET",
                "/api/dashboard");

            Assert.False(resultado.NextInvocado);
            Assert.Equal(403, resultado.StatusCode);
            Assert.Contains("SUSCRIPCION_SUSPENDIDA", resultado.Body);
        }

        [Fact]
        public async Task Middleware_PruebaVigente_PermiteTodo()
        {
            var dbName = Guid.NewGuid().ToString();
            var resultado = await InvocarMiddlewareAsync(
                dbName,
                new[] { NuevoTitular(1, "Prueba", DateTime.UtcNow.AddDays(10)) },
                "POST",
                "/api/loans");

            Assert.True(resultado.NextInvocado);
        }

        [Fact]
        public async Task Middleware_PruebaExpirada_PasaAVencidoAutomaticamente()
        {
            var dbName = Guid.NewGuid().ToString();
            var resultado = await InvocarMiddlewareAsync(
                dbName,
                new[] { NuevoTitular(1, "Prueba", DateTime.UtcNow.AddDays(-1)) },
                "POST",
                "/api/loans");

            Assert.False(resultado.NextInvocado);
            Assert.Equal(403, resultado.StatusCode);

            var services = new ServiceCollection()
                .AddDbContext<PrestaProContext>(o => o.UseInMemoryDatabase(dbName))
                .BuildServiceProvider();
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PrestaProContext>();
            var titular = await db.Prestamistas.FindAsync(1);
            Assert.Equal("Vencido", titular!.EstadoSuscripcion);
        }

        [Fact]
        public async Task Middleware_SuperAdmin_EstaExento()
        {
            var dbName = Guid.NewGuid().ToString();
            var resultado = await InvocarMiddlewareAsync(
                dbName,
                new Prestamista[0],
                "POST",
                "/api/superadmin/tenants",
                usuarioId: 99,
                empresaId: 99,
                rol: "SuperAdmin");

            Assert.True(resultado.NextInvocado);
        }

        [Fact]
        public async Task RecuperacionPassword_NoDevuelveElCodigo()
        {
            using var db = CrearContexto();
            db.Prestamistas.Add(NuevoTitular(1, "Activo"));
            await db.SaveChangesAsync();
            var service = CrearServicio(db);

            // La firma ya no devuelve el token: sólo envía el correo. Si el método
            // vuelve a exponer el código, este test deja de compilar.
            await service.GenerarTokenRecuperacionAsync("titular1@test.com");

            var empresa = await db.Prestamistas.FindAsync(1);
            Assert.NotNull(empresa!.ResetPasswordToken);
            // El código viaja sólo por correo; en la base queda su hash SHA-256 (64 hex).
            Assert.Equal(64, empresa.ResetPasswordToken!.Length);
        }
    }
}
