#nullable enable
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PrestaPro.Models;

namespace PrestaPro.Security;

public class IdempotencyMiddleware
{
    private readonly RequestDelegate _next;

    public IdempotencyMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IServiceProvider serviceProvider)
    {
        if (!context.Request.Headers.TryGetValue("Idempotency-Key", out var keyValues) ||
            string.IsNullOrWhiteSpace(keyValues.ToString()))
        {
            await _next(context);
            return;
        }

        var method = context.Request.Method.ToUpperInvariant();
        if (method != "POST" && method != "PUT" && method != "PATCH")
        {
            await _next(context);
            return;
        }

        var idempotencyKey = keyValues.ToString().Trim();
        var path = context.Request.Path.ToString().ToLowerInvariant();

        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PrestaProContext>();

        // Verificar si ya existe registro válido
        var existingRecord = await dbContext.IdempotencyRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Key == idempotencyKey && r.Path == path && r.Method == method && r.ExpiresAt > DateTime.UtcNow);

        if (existingRecord != null && !string.IsNullOrEmpty(existingRecord.ResponseBody))
        {
            context.Response.StatusCode = existingRecord.StatusCode;
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Headers["X-Cache"] = "Idempotent-Hit";
            await context.Response.WriteAsync(existingRecord.ResponseBody);
            return;
        }

        // Interceptar la respuesta para cachearla
        var originalBodyStream = context.Response.Body;
        using var memoryStream = new MemoryStream();
        context.Response.Body = memoryStream;

        try
        {
            await _next(context);

            memoryStream.Seek(0, SeekOrigin.Begin);
            var responseBody = await new StreamReader(memoryStream).ReadToEndAsync();
            memoryStream.Seek(0, SeekOrigin.Begin);

            if (context.Response.StatusCode >= 200 && context.Response.StatusCode < 500)
            {
                var record = new IdempotencyRecord
                {
                    Key = idempotencyKey,
                    Path = path,
                    Method = method,
                    RequestHash = ComputeHash(idempotencyKey + path),
                    StatusCode = context.Response.StatusCode,
                    ResponseBody = responseBody,
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddHours(24)
                };

                try
                {
                    dbContext.IdempotencyRecords.Add(record);
                    await dbContext.SaveChangesAsync();
                }
                catch
                {
                    // Si hubo inserción concurrente duplicada, ignorar excepción
                }
            }

            await memoryStream.CopyToAsync(originalBodyStream);
        }
        finally
        {
            context.Response.Body = originalBodyStream;
        }
    }

    private static string ComputeHash(string input)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}
