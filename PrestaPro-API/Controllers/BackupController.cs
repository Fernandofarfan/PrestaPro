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
        var pagosCount = await _context.Pagos.CountAsync(p => p.IdCuotaNavigation!.IdPrestamoNavigation.IdPrestamista == tenantId, cancellationToken);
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

        var garantesIds = prestatarios.Where(p => p.IdGarante.HasValue).Select(p => p.IdGarante!.Value).Distinct().ToList();
        var garantes = await _context.Garantes
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(g => garantesIds.Contains(g.IdGarante) && (g.IdPrestamista == null || g.IdPrestamista == tenantId))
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
                totalTablas = 10,
                totalRegistros = garantes.Count + prestatarios.Count + prestamos.Count + cuotas.Count + pagos.Count + movimientosCaja.Count + cierresCaja.Count + entregasBoveda.Count + notificaciones.Count
            },
            perfilEmpresa = prestamista,
            garantes,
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
    [RequestSizeLimit(50 * 1024 * 1024)]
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
        catch (JsonException)
        {
            return BadRequest(new { message = "El archivo no contiene un formato JSON válido." });
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("meta", out _))
            {
                return BadRequest(new { message = "Estructura de copia de seguridad inválida (falta sección 'meta')." });
            }

            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles
            };

            List<T> Leer<T>(string propiedad) =>
                root.TryGetProperty(propiedad, out var elemento) && elemento.ValueKind == JsonValueKind.Array
                    ? JsonSerializer.Deserialize<List<T>>(elemento.GetRawText(), jsonOptions) ?? new List<T>()
                    : new List<T>();

            List<Garante> garantes;
            List<Prestatario> prestatarios;
            List<Prestamo> prestamos;
            List<Cuota> cuotas;
            List<Pago> pagos;
            List<CajaMovimiento> movimientos;
            List<CierreCaja> cierres;
            List<EntregaBoveda> entregas;
            List<NotificacionLog> notificaciones;
            try
            {
                garantes = Leer<Garante>("garantes");
                prestatarios = Leer<Prestatario>("prestatarios");
                prestamos = Leer<Prestamo>("prestamos");
                cuotas = Leer<Cuota>("cuotas");
                pagos = Leer<Pago>("pagos");
                movimientos = Leer<CajaMovimiento>("movimientosCaja");
                cierres = Leer<CierreCaja>("cierresCaja");
                entregas = Leer<EntregaBoveda>("entregasBoveda");
                notificaciones = Leer<NotificacionLog>("notificaciones");
            }
            catch (JsonException ex)
            {
                return BadRequest(new { message = $"La copia de seguridad contiene datos con formato inválido: {ex.Message}" });
            }

            // Integridad referencial interna: todo debe pertenecer a la propia copia, nunca a registros de otras empresas.
            var dnisCopia = prestatarios.Select(p => p.Dni).ToHashSet();
            var prestamosCopia = prestamos.Select(p => p.IdPrestamo).ToHashSet();
            var cuotasCopia = cuotas.Select(c => c.IdCuota).ToHashSet();

            if (dnisCopia.Count != prestatarios.Count || prestamosCopia.Count != prestamos.Count || cuotasCopia.Count != cuotas.Count)
                return BadRequest(new { message = "La copia de seguridad contiene identificadores duplicados." });
            if (prestamos.Any(p => !dnisCopia.Contains(p.DniPrestatario)))
                return BadRequest(new { message = "La copia contiene préstamos asociados a clientes que no forman parte del respaldo." });
            if (cuotas.Any(c => !prestamosCopia.Contains(c.IdPrestamo)))
                return BadRequest(new { message = "La copia contiene cuotas asociadas a préstamos que no forman parte del respaldo." });
            if (pagos.Any(p => !cuotasCopia.Contains(p.IdCuota)))
                return BadRequest(new { message = "La copia contiene pagos asociados a cuotas que no forman parte del respaldo." });

            var dnisDeOtrasEmpresas = await _context.Prestatarios
                .IgnoreQueryFilters()
                .Where(p => dnisCopia.Contains(p.Dni) && p.IdPrestamista != tenantId)
                .Select(p => p.Dni)
                .ToListAsync(cancellationToken);

            if (dnisDeOtrasEmpresas.Count > 0)
                return BadRequest(new { message = $"Los siguientes DNI ya están registrados por otra empresa de la plataforma: {string.Join(", ", dnisDeOtrasEmpresas.Take(10))}." });

            var usuariosEmpresa = (await _context.Prestamistas
                .Where(p => p.Id == tenantId || p.EmpresaId == tenantId)
                .Select(p => p.Id)
                .ToListAsync(cancellationToken)).ToHashSet();

            int UsuarioValido(int? idUsuario) => idUsuario.HasValue && usuariosEmpresa.Contains(idUsuario.Value) ? idUsuario.Value : _currentUser.PrestamistaId;

            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
            try
            {
                await EliminarDatosEmpresaAsync(tenantId, cancellationToken);

                // Fase 1: entidades raíz (se generan nuevas claves para no colisionar con otras empresas
                // y mantener sincronizadas las secuencias/identity de PostgreSQL y SQL Server).
                var mapaGarantes = new Dictionary<int, Garante>();
                foreach (var g in garantes)
                {
                    var idOriginal = g.IdGarante;
                    g.IdGarante = 0;
                    g.IdPrestamista = tenantId;
                    g.PrestamistaNavigation = null;
                    g.Prestatarios = new List<Prestatario>();
                    _context.Garantes.Add(g);
                    mapaGarantes[idOriginal] = g;
                }

                foreach (var pr in prestatarios)
                {
                    var garante = pr.IdGarante.HasValue && mapaGarantes.TryGetValue(pr.IdGarante.Value, out var g) ? g : null;
                    pr.IdPrestamista = tenantId;
                    pr.IdGarante = null;
                    pr.IdGaranteNavigation = garante;
                    pr.Prestamos = new List<Prestamo>();
                    _context.Prestatarios.Add(pr);
                }

                var mapaPrestamos = new Dictionary<int, Prestamo>();
                foreach (var p in prestamos)
                {
                    var idOriginal = p.IdPrestamo;
                    p.IdPrestamo = 0;
                    p.IdPrestamista = tenantId;
                    p.RowVersion = null;
                    p.Cuota = new List<Cuota>();
                    p.DniPrestatarioNavigation = null;
                    p.IdEstadoNavigation = null;
                    p.IdPrestamistaNavigation = null;
                    p.IdSistAmortizacionNavigation = null;
                    _context.Prestamos.Add(p);
                    mapaPrestamos[idOriginal] = p;
                }

                var mapaCuotas = new Dictionary<int, Cuota>();
                foreach (var c in cuotas)
                {
                    var idOriginal = c.IdCuota;
                    var prestamo = mapaPrestamos[c.IdPrestamo];
                    c.IdCuota = 0;
                    c.IdPrestamo = 0;
                    c.RowVersion = null;
                    c.IdPrestamoNavigation = prestamo;
                    c.IdEstadoNavigation = null!;
                    c.Pagos = new List<Pago>();
                    _context.Cuotas.Add(c);
                    mapaCuotas[idOriginal] = c;
                }

                var mapaCierres = new Dictionary<int, CierreCaja>();
                foreach (var c in cierres)
                {
                    var idOriginal = c.IdCierre;
                    c.IdCierre = 0;
                    c.IdPrestamista = tenantId;
                    c.IdUsuarioCierre = UsuarioValido(c.IdUsuarioCierre);
                    c.PrestamistaNavigation = null;
                    _context.CierresCajas.Add(c);
                    mapaCierres[idOriginal] = c;
                }

                var mapaEntregas = new Dictionary<int, EntregaBoveda>();
                foreach (var e in entregas)
                {
                    var idOriginal = e.IdEntrega;
                    e.IdEntrega = 0;
                    e.IdEmpresa = tenantId;
                    e.IdCobrador = UsuarioValido(e.IdCobrador);
                    e.IdSupervisor = UsuarioValido(e.IdSupervisor);
                    e.Cobrador = null;
                    e.Supervisor = null;
                    _context.EntregasBoveda.Add(e);
                    mapaEntregas[idOriginal] = e;
                }

                foreach (var n in notificaciones)
                {
                    n.Id = 0;
                    n.IdPrestamista = tenantId;
                    n.PrestamistaNavigation = null;
                    _context.NotificacionLogs.Add(n);
                }

                await _context.SaveChangesAsync(cancellationToken);

                // Fase 2: pagos (dependen de cuotas y, opcionalmente, de entregas a bóveda)
                var mapaPagos = new Dictionary<int, Pago>();
                foreach (var pg in pagos)
                {
                    var idOriginal = pg.IdPago;
                    var cuota = mapaCuotas[pg.IdCuota];
                    pg.IdPago = 0;
                    pg.IdCuota = cuota.IdCuota;
                    pg.RowVersion = null;
                    pg.IdCuotaNavigation = null;
                    pg.IdMedioPagoNavigation = null;
                    pg.IdUsuarioCobrador = pg.IdUsuarioCobrador.HasValue && usuariosEmpresa.Contains(pg.IdUsuarioCobrador.Value) ? pg.IdUsuarioCobrador : null;
                    pg.IdEntregaBoveda = pg.IdEntregaBoveda.HasValue && mapaEntregas.TryGetValue(pg.IdEntregaBoveda.Value, out var entrega) ? entrega.IdEntrega : null;
                    _context.Pagos.Add(pg);
                    mapaPagos[idOriginal] = pg;
                }

                await _context.SaveChangesAsync(cancellationToken);

                // Fase 3: movimientos de caja (referencian préstamos, pagos y cierres ya restaurados)
                foreach (var m in movimientos)
                {
                    m.IdMovimiento = 0;
                    m.IdPrestamista = tenantId;
                    m.RowVersion = null;
                    m.IdPrestamo = m.IdPrestamo.HasValue && mapaPrestamos.TryGetValue(m.IdPrestamo.Value, out var prestamo) ? prestamo.IdPrestamo : null;
                    m.IdPago = m.IdPago.HasValue && mapaPagos.TryGetValue(m.IdPago.Value, out var pago) ? pago.IdPago : null;
                    m.IdCierreCaja = m.IdCierreCaja.HasValue && mapaCierres.TryGetValue(m.IdCierreCaja.Value, out var cierre) ? cierre.IdCierre : null;
                    m.PrestamistaNavigation = null;
                    m.PrestamoNavigation = null;
                    m.PagoNavigation = null;
                    m.CierreCajaNavigation = null;
                    _context.CajaMovimientos.Add(m);
                }

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return Ok(new
                {
                    success = true,
                    message = "Copia de seguridad restaurada exitosamente.",
                    totalRestaurados = garantes.Count + prestatarios.Count + prestamos.Count + cuotas.Count + pagos.Count + movimientos.Count + cierres.Count + entregas.Count + notificaciones.Count,
                    desglose = new
                    {
                        garantes = garantes.Count,
                        prestatarios = prestatarios.Count,
                        prestamos = prestamos.Count,
                        cuotas = cuotas.Count,
                        pagos = pagos.Count,
                        movimientosCaja = movimientos.Count,
                        cierresCaja = cierres.Count,
                        entregasBoveda = entregas.Count,
                        notificaciones = notificaciones.Count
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

    private async Task EliminarDatosEmpresaAsync(int tenantId, CancellationToken cancellationToken)
    {
        var prestamosActuales = await _context.Prestamos
            .Where(p => p.IdPrestamista == tenantId)
            .Select(p => p.IdPrestamo)
            .ToListAsync(cancellationToken);

        var cuotasActuales = await _context.Cuotas
            .Where(c => prestamosActuales.Contains(c.IdPrestamo))
            .Select(c => c.IdCuota)
            .ToListAsync(cancellationToken);

        _context.CajaMovimientos.RemoveRange(await _context.CajaMovimientos.Where(m => m.IdPrestamista == tenantId).ToListAsync(cancellationToken));
        _context.Pagos.RemoveRange(await _context.Pagos.Where(p => cuotasActuales.Contains(p.IdCuota)).ToListAsync(cancellationToken));
        _context.Cuotas.RemoveRange(await _context.Cuotas.Where(c => prestamosActuales.Contains(c.IdPrestamo)).ToListAsync(cancellationToken));
        _context.CierresCajas.RemoveRange(await _context.CierresCajas.Where(c => c.IdPrestamista == tenantId).ToListAsync(cancellationToken));
        _context.EntregasBoveda.RemoveRange(await _context.EntregasBoveda.Where(e => e.IdEmpresa == tenantId).ToListAsync(cancellationToken));
        _context.NotificacionLogs.RemoveRange(await _context.NotificacionLogs.Where(n => n.IdPrestamista == tenantId).ToListAsync(cancellationToken));
        _context.Prestamos.RemoveRange(await _context.Prestamos.Where(p => p.IdPrestamista == tenantId).ToListAsync(cancellationToken));
        await _context.SaveChangesAsync(cancellationToken);

        _context.Prestatarios.RemoveRange(await _context.Prestatarios.Where(p => p.IdPrestamista == tenantId).ToListAsync(cancellationToken));
        await _context.SaveChangesAsync(cancellationToken);

        _context.Garantes.RemoveRange(await _context.Garantes.IgnoreQueryFilters().Where(g => g.IdPrestamista == tenantId).ToListAsync(cancellationToken));
        await _context.SaveChangesAsync(cancellationToken);
    }
}
