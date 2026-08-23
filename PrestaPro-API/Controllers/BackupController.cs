#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrestaPro.Models;
using PrestaPro.Security;

namespace PrestaPro.Controllers;

[Route("api/backup")]
[ApiController]
[Authorize]
public class BackupController : ControllerBase
{
    private readonly PrestaProContext _context;
    private readonly ICurrentUserService _currentUser;

    public BackupController(PrestaProContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    [HttpGet("summary")]
    public async Task<ActionResult> GetBackupSummary(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin && !_currentUser.IsSupervisor)
            return Forbid();

        var tenantId = _currentUser.TenantId;

        var prestamosCount = await _context.Prestamos.CountAsync(p => p.IdPrestamista == tenantId, cancellationToken);
        var prestatariosCount = await _context.Prestatarios.CountAsync(p => p.IdPrestamista == tenantId, cancellationToken);
        var cuotasCount = await _context.Cuotas.CountAsync(c => c.IdPrestamoNavigation.IdPrestamista == tenantId, cancellationToken);
        var pagosCount = await _context.Pagos.CountAsync(p => p.IdCuotaNavigation.IdPrestamoNavigation.IdPrestamista == tenantId, cancellationToken);
        var movimientosCount = await _context.CajaMovimientos.CountAsync(m => m.IdPrestamista == tenantId, cancellationToken);
        var cierresCount = await _context.CierresCajas.CountAsync(c => c.IdPrestamista == tenantId, cancellationToken);

        var totalRegistros = prestamosCount + prestatariosCount + cuotasCount + pagosCount + movimientosCount + cierresCount;

        return Ok(new
        {
            empresaId = tenantId,
            fechaGeneracion = DateTime.UtcNow,
            totalRegistros,
            desglose = new
            {
                prestamos = prestamosCount,
                prestatarios = prestatariosCount,
                cuotas = cuotasCount,
                pagos = pagosCount,
                movimientosCaja = movimientosCount,
                cierresCaja = cierresCount
            },
            estado = "Óptimo",
            motorBd = _context.Database.ProviderName
        });
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportBackup(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
            return Forbid();

        var tenantId = _currentUser.TenantId;

        var prestamista = await _context.Prestamistas
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == tenantId, cancellationToken);

        if (prestamista != null)
        {
            prestamista.ContraseniaHash = "[REDACTED]";
            prestamista.ResetPasswordToken = null;
        }

        var prestatarios = await _context.Prestatarios
            .AsNoTracking()
            .Where(p => p.IdPrestamista == tenantId)
            .ToListAsync(cancellationToken);

        var prestamos = await _context.Prestamos
            .AsNoTracking()
            .Where(p => p.IdPrestamista == tenantId)
            .ToListAsync(cancellationToken);

        var prestamosIds = prestamos.Select(p => p.IdPrestamo).ToList();

        var cuotas = await _context.Cuotas
            .AsNoTracking()
            .Where(c => prestamosIds.Contains(c.IdPrestamo))
            .ToListAsync(cancellationToken);

        var cuotasIds = cuotas.Select(c => c.IdCuota).ToList();

        var pagos = await _context.Pagos
            .AsNoTracking()
            .Where(p => cuotasIds.Contains(p.IdCuota))
            .ToListAsync(cancellationToken);

        var movimientosCaja = await _context.CajaMovimientos
            .AsNoTracking()
            .Where(m => m.IdPrestamista == tenantId)
            .ToListAsync(cancellationToken);

        var cierresCaja = await _context.CierresCajas
            .AsNoTracking()
            .Where(c => c.IdPrestamista == tenantId)
            .ToListAsync(cancellationToken);

        var entregasBoveda = await _context.EntregasBoveda
            .AsNoTracking()
            .Where(e => e.IdEmpresa == tenantId)
            .ToListAsync(cancellationToken);

        var notificaciones = await _context.NotificacionLogs
            .AsNoTracking()
            .Where(n => n.IdPrestamista == tenantId)
            .ToListAsync(cancellationToken);

        var backupData = new
        {
            meta = new
            {
                version = "PrestaPro 2.0 Enterprise Backup",
                empresaId = tenantId,
                nombreEmpresa = prestamista?.NombreFantasia ?? $"{prestamista?.Nombre} {prestamista?.Apellido}",
                cuit = prestamista?.Cuit,
                fechaExportacionUtc = DateTime.UtcNow,
                totalTablas = 9,
                totalRegistros = prestatarios.Count + prestamos.Count + cuotas.Count + pagos.Count + movimientosCaja.Count + cierresCaja.Count
            },
            perfilEmpresa = prestamista,
            prestatarios,
            prestamos,
            cuotas,
            pagos,
            movimientosCaja,
            cierresCaja,
            entregasBoveda,
            notificaciones
        };

        var jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles
        };

        var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(backupData, jsonOptions);
        var filename = $"PrestaPro_Backup_Empresa_{tenantId}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json";

        return File(jsonBytes, "application/json", filename);
    }

    [HttpPost("restore")]
    public async Task<IActionResult> RestoreBackup([FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
            return Forbid();

        var tenantId = _currentUser.TenantId;

        string jsonContent;
        if (file != null && file.Length > 0)
        {
            using var reader = new StreamReader(file.OpenReadStream());
            jsonContent = await reader.ReadToEndAsync(cancellationToken);
        }
        else if (Request.HasJsonContentType())
        {
            using var reader = new StreamReader(Request.Body);
            jsonContent = await reader.ReadToEndAsync(cancellationToken);
        }
        else
        {
            return BadRequest(new { message = "Debe proporcionar un archivo JSON de copia de seguridad o un cuerpo JSON válido." });
        }

        if (string.IsNullOrWhiteSpace(jsonContent))
        {
            return BadRequest(new { message = "El contenido del archivo de copia de seguridad está vacío." });
        }

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(jsonContent);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"El archivo no contiene un formato JSON válido: {ex.Message}" });
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (!root.TryGetProperty("meta", out var metaElem))
            {
                return BadRequest(new { message = "Estructura de copia de seguridad inválida (falta sección 'meta')." });
            }

            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles
            };

            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
            try
            {
                // 1. Eliminar datos existentes del tenant en orden seguro de dependencias
                var prestamosActuales = await _context.Prestamos
                    .Where(p => p.IdPrestamista == tenantId)
                    .Select(p => p.IdPrestamo)
                    .ToListAsync(cancellationToken);

                var cuotasActuales = await _context.Cuotas
                    .Where(c => prestamosActuales.Contains(c.IdPrestamo))
                    .Select(c => c.IdCuota)
                    .ToListAsync(cancellationToken);

                var pagosAEliminar = await _context.Pagos
                    .Where(p => cuotasActuales.Contains(p.IdCuota))
                    .ToListAsync(cancellationToken);
                _context.Pagos.RemoveRange(pagosAEliminar);

                var cuotasAEliminar = await _context.Cuotas
                    .Where(c => prestamosActuales.Contains(c.IdPrestamo))
                    .ToListAsync(cancellationToken);
                _context.Cuotas.RemoveRange(cuotasAEliminar);

                var movsAEliminar = await _context.CajaMovimientos
                    .Where(m => m.IdPrestamista == tenantId)
                    .ToListAsync(cancellationToken);
                _context.CajaMovimientos.RemoveRange(movsAEliminar);

                var cierresAEliminar = await _context.CierresCajas
                    .Where(c => c.IdPrestamista == tenantId)
                    .ToListAsync(cancellationToken);
                _context.CierresCajas.RemoveRange(cierresAEliminar);

                var entregasAEliminar = await _context.EntregasBoveda
                    .Where(e => e.IdEmpresa == tenantId)
                    .ToListAsync(cancellationToken);
                _context.EntregasBoveda.RemoveRange(entregasAEliminar);

                var notifsAEliminar = await _context.NotificacionLogs
                    .Where(n => n.IdPrestamista == tenantId)
                    .ToListAsync(cancellationToken);
                _context.NotificacionLogs.RemoveRange(notifsAEliminar);

                var prestamosAEliminar = await _context.Prestamos
                    .Where(p => p.IdPrestamista == tenantId)
                    .ToListAsync(cancellationToken);
                _context.Prestamos.RemoveRange(prestamosAEliminar);

                var prestatariosAEliminar = await _context.Prestatarios
                    .Where(p => p.IdPrestamista == tenantId)
                    .ToListAsync(cancellationToken);
                _context.Prestatarios.RemoveRange(prestatariosAEliminar);

                await _context.SaveChangesAsync(cancellationToken);

                // 2. Restaurar Prestatarios
                int prestatariosCount = 0;
                if (root.TryGetProperty("prestatarios", out var prestatariosElem) && prestatariosElem.ValueKind == JsonValueKind.Array)
                {
                    var prestatariosList = JsonSerializer.Deserialize<List<Prestatario>>(prestatariosElem.GetRawText(), jsonOptions) ?? new();
                    foreach (var pr in prestatariosList)
                    {
                        pr.IdPrestamista = tenantId;
                        pr.Prestamos = null!;
                        pr.IdGaranteNavigation = null;
                        _context.Prestatarios.Add(pr);
                        prestatariosCount++;
                    }
                    await _context.SaveChangesAsync(cancellationToken);
                }

                // 3. Restaurar Préstamos
                int prestamosCount = 0;
                if (root.TryGetProperty("prestamos", out var prestamosElem) && prestamosElem.ValueKind == JsonValueKind.Array)
                {
                    var prestamosList = JsonSerializer.Deserialize<List<Prestamo>>(prestamosElem.GetRawText(), jsonOptions) ?? new();
                    foreach (var p in prestamosList)
                    {
                        p.IdPrestamista = tenantId;
                        p.Cuota = null!;
                        p.DniPrestatarioNavigation = null!;
                        p.IdEstadoNavigation = null!;
                        p.IdPrestamistaNavigation = null!;
                        p.IdSistAmortizacionNavigation = null!;
                        _context.Prestamos.Add(p);
                        prestamosCount++;
                    }
                    await _context.SaveChangesAsync(cancellationToken);
                }

                // 4. Restaurar Cuotas
                int cuotasCount = 0;
                if (root.TryGetProperty("cuotas", out var cuotasElem) && cuotasElem.ValueKind == JsonValueKind.Array)
                {
                    var cuotasList = JsonSerializer.Deserialize<List<Cuota>>(cuotasElem.GetRawText(), jsonOptions) ?? new();
                    foreach (var c in cuotasList)
                    {
                        c.IdEstadoNavigation = null!;
                        c.IdPrestamoNavigation = null!;
                        c.Pagos = null!;
                        _context.Cuotas.Add(c);
                        cuotasCount++;
                    }
                    await _context.SaveChangesAsync(cancellationToken);
                }

                // 5. Restaurar Pagos
                int pagosCount = 0;
                if (root.TryGetProperty("pagos", out var pagosElem) && pagosElem.ValueKind == JsonValueKind.Array)
                {
                    var pagosList = JsonSerializer.Deserialize<List<Pago>>(pagosElem.GetRawText(), jsonOptions) ?? new();
                    foreach (var pg in pagosList)
                    {
                        pg.IdCuotaNavigation = null!;
                        pg.IdMedioPagoNavigation = null!;
                        _context.Pagos.Add(pg);
                        pagosCount++;
                    }
                    await _context.SaveChangesAsync(cancellationToken);
                }

                // 6. Restaurar Movimientos de Caja
                int movsCount = 0;
                if (root.TryGetProperty("movimientosCaja", out var movsElem) && movsElem.ValueKind == JsonValueKind.Array)
                {
                    var movsList = JsonSerializer.Deserialize<List<CajaMovimiento>>(movsElem.GetRawText(), jsonOptions) ?? new();
                    foreach (var m in movsList)
                    {
                        m.IdPrestamista = tenantId;
                        m.PrestamistaNavigation = null!;
                        m.PrestamoNavigation = null;
                        m.PagoNavigation = null;
                        _context.CajaMovimientos.Add(m);
                        movsCount++;
                    }
                    await _context.SaveChangesAsync(cancellationToken);
                }

                // 7. Restaurar Cierres de Caja
                int cierresCount = 0;
                if (root.TryGetProperty("cierresCaja", out var cierresElem) && cierresElem.ValueKind == JsonValueKind.Array)
                {
                    var cierresList = JsonSerializer.Deserialize<List<CierreCaja>>(cierresElem.GetRawText(), jsonOptions) ?? new();
                    foreach (var c in cierresList)
                    {
                        c.IdPrestamista = tenantId;
                        c.PrestamistaNavigation = null!;
                        _context.CierresCajas.Add(c);
                        cierresCount++;
                    }
                    await _context.SaveChangesAsync(cancellationToken);
                }

                // 8. Restaurar Entregas a Bóveda
                int entregasCount = 0;
                if (root.TryGetProperty("entregasBoveda", out var entregasElem) && entregasElem.ValueKind == JsonValueKind.Array)
                {
                    var entregasList = JsonSerializer.Deserialize<List<EntregaBoveda>>(entregasElem.GetRawText(), jsonOptions) ?? new();
                    foreach (var e in entregasList)
                    {
                        e.IdEmpresa = tenantId;
                        e.Cobrador = null!;
                        e.Supervisor = null!;
                        _context.EntregasBoveda.Add(e);
                        entregasCount++;
                    }
                    await _context.SaveChangesAsync(cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);

                return Ok(new
                {
                    success = true,
                    message = "Copia de seguridad restaurada exitosamente.",
                    totalRestaurados = prestatariosCount + prestamosCount + cuotasCount + pagosCount + movsCount + cierresCount + entregasCount,
                    desglose = new
                    {
                        prestatarios = prestatariosCount,
                        prestamos = prestamosCount,
                        cuotas = cuotasCount,
                        pagos = pagosCount,
                        movimientosCaja = movsCount,
                        cierresCaja = cierresCount,
                        entregasBoveda = entregasCount
                    },
                    fechaRestauracionUtc = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                return StatusCode(500, new { message = $"Error al restaurar la copia de seguridad: {ex.Message}", detalle = ex.InnerException?.Message });
            }
        }
    }
}
