#nullable enable
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PrestaPro.Models;

namespace PrestaPro.Security;

/// <summary>
/// Aplica el estado de la suscripción SaaS de la empresa en cada request autenticado:
/// - "Prueba" vencida pasa automáticamente a "Vencido".
/// - "Suspendido" bloquea todas las operaciones de la empresa.
/// - "Vencido" deja la cuenta en modo solo lectura (GET/HEAD/OPTIONS) para que el cliente
///   pueda consultar y exportar sus datos mientras regulariza el pago.
/// El SuperAdmin de plataforma queda exento. La suscripción se lee del titular de la
/// empresa (Prestamista con Id == EmpresaId).
/// </summary>
public class SubscriptionEnforcementMiddleware
{
    private static readonly string[] MetodosLectura = { "GET", "HEAD", "OPTIONS" };

    // Escrituras permitidas aunque la suscripción esté vencida: perfil propio y cierre de sesión.
    private static readonly string[] RutasEscrituraPermitidas =
    {
        "/api/lenders/me",
        "/api/lenders/revoke-token"
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<SubscriptionEnforcementMiddleware> _logger;

    public SubscriptionEnforcementMiddleware(RequestDelegate next, ILogger<SubscriptionEnforcementMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IServiceProvider serviceProvider)
    {
        if (context.User.Identity?.IsAuthenticated != true || EsSuperAdmin(context.User))
        {
            await _next(context);
            return;
        }

        var empresaIdClaim = context.User.FindFirst("EmpresaId")?.Value
                             ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(empresaIdClaim, out var empresaId) || empresaId <= 0)
        {
            await _next(context);
            return;
        }

        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PrestaProContext>();

        var titular = await dbContext.Prestamistas
            .FirstOrDefaultAsync(p => p.Id == empresaId, context.RequestAborted);

        // Empresas dadas de alta antes de la migración multi-empresa pueden tener EmpresaId
        // apuntando a un miembro; si no existe el titular, se intenta con el propio usuario.
        if (titular == null)
        {
            var usuarioIdClaim = context.User.FindFirst("IdPrestamista")?.Value
                                 ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(usuarioIdClaim, out var usuarioId))
            {
                titular = await dbContext.Prestamistas
                    .FirstOrDefaultAsync(p => p.Id == usuarioId, context.RequestAborted);
            }
        }

        if (titular == null)
        {
            await _next(context);
            return;
        }

        // Si se resolvió un miembro del equipo (o un token antiguo sin claim EmpresaId),
        // la suscripción vive en la cuenta titular de la empresa.
        if (titular.EmpresaId.HasValue && titular.EmpresaId.Value != titular.Id)
        {
            var titularEmpresa = await dbContext.Prestamistas
                .FirstOrDefaultAsync(p => p.Id == titular.EmpresaId.Value, context.RequestAborted);
            if (titularEmpresa != null) titular = titularEmpresa;
        }

        // Vencimiento automático del periodo de prueba.
        if (string.Equals(titular.EstadoSuscripcion, "Prueba", StringComparison.OrdinalIgnoreCase)
            && titular.FechaVencimientoSuscripcion.HasValue
            && titular.FechaVencimientoSuscripcion.Value <= DateTime.UtcNow)
        {
            titular.EstadoSuscripcion = "Vencido";
            await dbContext.SaveChangesAsync(context.RequestAborted);
            _logger.LogInformation("Suscripción de la empresa {EmpresaId} venció y pasó a estado Vencido", empresaId);
        }

        var estado = titular.EstadoSuscripcion ?? "Activo";

        if (string.Equals(estado, "Suspendido", StringComparison.OrdinalIgnoreCase))
        {
            await WriteJsonAsync(context, StatusCodes.Status403Forbidden,
                "La suscripción de la empresa está suspendida. Contacte al administrador de la plataforma.",
                "SUSCRIPCION_SUSPENDIDA");
            return;
        }

        if (string.Equals(estado, "Vencido", StringComparison.OrdinalIgnoreCase)
            && !EsLecturaOPermitida(context))
        {
            await WriteJsonAsync(context, StatusCodes.Status403Forbidden,
                "La suscripción de la empresa venció. El sistema quedó en modo solo lectura: puede consultar y exportar sus datos, pero no registrar operaciones nuevas hasta regularizar el pago.",
                "SUSCRIPCION_VENCIDA");
            return;
        }

        await _next(context);
    }

    private static bool EsSuperAdmin(ClaimsPrincipal user) =>
        string.Equals(user.FindFirst(ClaimTypes.Role)?.Value, "SuperAdmin", StringComparison.OrdinalIgnoreCase);

    private static bool EsLecturaOPermitida(HttpContext context)
    {
        var metodo = context.Request.Method.ToUpperInvariant();
        if (Array.IndexOf(MetodosLectura, metodo) >= 0) return true;

        var path = context.Request.Path.Value ?? string.Empty;
        return Array.Exists(RutasEscrituraPermitidas, ruta =>
            path.Equals(ruta, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(ruta + "/", StringComparison.OrdinalIgnoreCase));
    }

    private static async Task WriteJsonAsync(HttpContext context, int statusCode, string message, string codigo)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(
            $"{{\"message\":\"{System.Text.Json.JsonEncodedText.Encode(message)}\",\"codigo\":\"{codigo}\"}}");
    }
}
