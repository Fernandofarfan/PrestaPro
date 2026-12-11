#nullable enable
using System;
using System.IO;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PrestaPro.Models;

namespace PrestaPro.Security;

/// <summary>
/// Evita la doble ejecución de operaciones mutantes (cobros, transferencias, etc.) reintentadas con la misma
/// cabecera Idempotency-Key. Sólo aplica a usuarios autenticados y la clave queda aislada por usuario, de modo
/// que nunca se reutiliza ni se expone la respuesta de otra sesión (p. ej. tokens de login).
/// </summary>
public class IdempotencyMiddleware
{
    public const string HeaderName = "Idempotency-Key";
    private const int MaxKeyLength = 100;
    private const int MaxPathLength = 255;
    private static readonly TimeSpan RecordTtl = TimeSpan.FromHours(24);

    private readonly RequestDelegate _next;
    private readonly ILogger<IdempotencyMiddleware> _logger;

    public IdempotencyMiddleware(RequestDelegate next, ILogger<IdempotencyMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IServiceProvider serviceProvider)
    {
        var method = context.Request.Method.ToUpperInvariant();
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if ((method != "POST" && method != "PUT" && method != "PATCH") ||
            context.User.Identity?.IsAuthenticated != true ||
            string.IsNullOrWhiteSpace(userId) ||
            !context.Request.Headers.TryGetValue(HeaderName, out var keyValues))
        {
            await _next(context);
            return;
        }

        var idempotencyKey = keyValues.ToString().Trim();
        if (idempotencyKey.Length == 0 || idempotencyKey.Length > MaxKeyLength)
        {
            await _next(context);
            return;
        }

        var scopedKey = $"{userId}:{idempotencyKey}";
        var path = context.Request.Path.ToString().ToLowerInvariant();
        if (path.Length > MaxPathLength) path = path[..MaxPathLength];

        context.Request.EnableBuffering();
        var requestHash = await ComputeBodyHashAsync(context.Request, method, context.RequestAborted);

        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PrestaProContext>();

        var existingRecord = await dbContext.IdempotencyRecords
            .FirstOrDefaultAsync(r => r.Key == scopedKey && r.Path == path, context.RequestAborted);

        if (existingRecord != null && existingRecord.ExpiresAt <= DateTime.UtcNow)
        {
            dbContext.IdempotencyRecords.Remove(existingRecord);
            await dbContext.SaveChangesAsync(context.RequestAborted);
            existingRecord = null;
        }

        if (existingRecord != null)
        {
            if (existingRecord.RequestHash != requestHash)
            {
                await WriteJsonAsync(context, StatusCodes.Status422UnprocessableEntity,
                    "{\"message\":\"La clave de idempotencia ya fue utilizada con una solicitud diferente.\"}");
                return;
            }

            if (existingRecord.StatusCode == 0)
            {
                await WriteJsonAsync(context, StatusCodes.Status409Conflict,
                    "{\"message\":\"Ya hay una solicitud idéntica en proceso. Reintente en unos segundos.\"}");
                return;
            }

            context.Response.Headers["X-Idempotent-Replay"] = "true";
            await WriteJsonAsync(context, existingRecord.StatusCode, existingRecord.ResponseBody ?? string.Empty);
            return;
        }

        var record = new IdempotencyRecord
        {
            Key = scopedKey,
            Path = path,
            Method = method,
            RequestHash = requestHash,
            StatusCode = 0,
            PrestamistaId = int.TryParse(userId, out var parsedUserId) ? parsedUserId : null,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.Add(RecordTtl)
        };

        dbContext.IdempotencyRecords.Add(record);
        try
        {
            await dbContext.SaveChangesAsync(context.RequestAborted);
        }
        catch (DbUpdateException)
        {
            await WriteJsonAsync(context, StatusCodes.Status409Conflict,
                "{\"message\":\"Ya hay una solicitud idéntica en proceso. Reintente en unos segundos.\"}");
            return;
        }

        var originalBodyStream = context.Response.Body;
        using var responseBuffer = new MemoryStream();
        context.Response.Body = responseBuffer;
        var completed = false;

        try
        {
            await _next(context);
            completed = true;
        }
        finally
        {
            context.Response.Body = originalBodyStream;
            if (!completed)
            {
                await ReleaseRecordAsync(dbContext, record);
            }
        }

        responseBuffer.Seek(0, SeekOrigin.Begin);
        var statusCode = context.Response.StatusCode;
        var isJson = context.Response.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true;

        if (statusCode is >= 200 and < 300 && isJson)
        {
            using var reader = new StreamReader(responseBuffer, leaveOpen: true);
            record.StatusCode = statusCode;
            record.ResponseBody = await reader.ReadToEndAsync();
            try
            {
                await dbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo persistir la respuesta idempotente para {Path}", path);
            }
        }
        else
        {
            await ReleaseRecordAsync(dbContext, record);
        }

        responseBuffer.Seek(0, SeekOrigin.Begin);
        await responseBuffer.CopyToAsync(originalBodyStream);
    }

    private async Task ReleaseRecordAsync(PrestaProContext dbContext, IdempotencyRecord record)
    {
        try
        {
            dbContext.IdempotencyRecords.Remove(record);
            await dbContext.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo liberar el registro idempotente {Key}", record.Key);
        }
    }

    private static async Task<string> ComputeBodyHashAsync(HttpRequest request, string method, System.Threading.CancellationToken cancellationToken)
    {
        request.Body.Position = 0;
        var bodyHash = await SHA256.HashDataAsync(request.Body, cancellationToken);
        request.Body.Position = 0;
        return $"{method}:{Convert.ToHexString(bodyHash)}";
    }

    private static async Task WriteJsonAsync(HttpContext context, int statusCode, string body)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(body);
    }
}
