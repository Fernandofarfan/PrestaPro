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
}
