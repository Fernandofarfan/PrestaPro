#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations;

public class CajaService : ICajaService
{
    private readonly PrestaProContext _context;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;

    public CajaService(PrestaProContext context, IMapper mapper, ICurrentUserService currentUser)
    {
        _context = context;
        _mapper = mapper;
        _currentUser = currentUser;
    }

    public async Task<ResumenCajaDTO> GetResumenCajaAsync(DateTime? fecha = null, CancellationToken cancellationToken = default)
    {
        var targetDate = (fecha ?? DateTime.Today).Date;
        var tenantId = _currentUser.TenantId;

        var totalIngresosHistoricos = await _context.CajaMovimientos
            .Where(m => m.IdPrestamista == tenantId && m.Tipo == "Ingreso")
            .SumAsync(m => (decimal?)m.Monto, cancellationToken) ?? 0m;

        var totalEgresosHistoricos = await _context.CajaMovimientos
            .Where(m => m.IdPrestamista == tenantId && m.Tipo == "Egreso")
            .SumAsync(m => (decimal?)m.Monto, cancellationToken) ?? 0m;

        var saldoTotal = totalIngresosHistoricos - totalEgresosHistoricos;

        var saldoEfectivo = await _context.CajaMovimientos
            .Where(m => m.IdPrestamista == tenantId && (m.Tipo == "Ingreso" || m.Tipo == "Egreso") && (m.MedioPago == null || m.MedioPago == "" || EF.Functions.Like(m.MedioPago, "%Efectivo%")))
            .SumAsync(m => (decimal?)(m.Tipo == "Ingreso" ? m.Monto : -m.Monto), cancellationToken) ?? 0m;

        var saldoBilleteras = await _context.CajaMovimientos
            .Where(m => m.IdPrestamista == tenantId && (m.Tipo == "Ingreso" || m.Tipo == "Egreso") && (
                EF.Functions.Like(m.MedioPago, "%Mercado%") ||
                EF.Functions.Like(m.MedioPago, "%Billetera%") ||
                EF.Functions.Like(m.MedioPago, "%Virtual%") ||
                EF.Functions.Like(m.MedioPago, "%CVU%")))
            .SumAsync(m => (decimal?)(m.Tipo == "Ingreso" ? m.Monto : -m.Monto), cancellationToken) ?? 0m;

        var saldoBancos = saldoTotal - saldoEfectivo - saldoBilleteras;

        var movimientosDelDia = await _context.CajaMovimientos
            .Where(m => m.IdPrestamista == tenantId && m.Fecha.Date == targetDate)
            .ToListAsync(cancellationToken);

        var ingresosDia = movimientosDelDia
            .Where(m => m.Tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase))
            .Sum(m => m.Monto);

        var egresosDia = movimientosDelDia
            .Where(m => m.Tipo.Equals("Egreso", StringComparison.OrdinalIgnoreCase))
            .Sum(m => m.Monto);

        var cobrosDia = movimientosDelDia
            .Where(m => m.IdPago.HasValue)
            .Sum(m => m.Monto);

        var prestamosDia = movimientosDelDia
            .Where(m => m.IdPrestamo.HasValue && m.Tipo.Equals("Egreso", StringComparison.OrdinalIgnoreCase))
            .Sum(m => m.Monto);

        var movimientosRecientes = await _context.CajaMovimientos
            .Where(m => m.IdPrestamista == tenantId)
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.IdMovimiento)
            .Take(50)
            .ToListAsync(cancellationToken);

        return new ResumenCajaDTO
        {
            Fecha = targetDate,
            SaldoTotal = saldoTotal,
            SaldoEfectivo = saldoEfectivo,
            SaldoBancos = saldoBancos,
            SaldoBilleteras = saldoBilleteras,
            IngresosDelDia = ingresosDia,
            EgresosDelDia = egresosDia,
            CobranzasMonto = cobrosDia,
            PrestamosOtorgadosMonto = prestamosDia,
            MovimientosRecientes = _mapper.Map<List<CajaMovimientoDTO>>(movimientosRecientes)
        };
    }

    public async Task<List<CajaMovimientoDTO>> GetMovimientosAsync(DateTime? desde = null, DateTime? hasta = null, string? tipo = null, CancellationToken cancellationToken = default)
    {
        var tenantId = _currentUser.TenantId;

        var query = _context.CajaMovimientos
            .Where(m => m.IdPrestamista == tenantId)
            .AsQueryable();

        if (desde.HasValue)
            query = query.Where(m => m.Fecha.Date >= desde.Value.Date);

        if (hasta.HasValue)
            query = query.Where(m => m.Fecha.Date <= hasta.Value.Date);

        if (!string.IsNullOrWhiteSpace(tipo) && !tipo.Equals("Todos", StringComparison.OrdinalIgnoreCase))
            query = query.Where(m => m.Tipo == tipo);

        var lista = await query
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.IdMovimiento)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<CajaMovimientoDTO>>(lista);
    }

    public async Task<CajaMovimientoDTO> RegistrarMovimientoManualAsync(NuevoMovimientoCajaDTO dto, CancellationToken cancellationToken = default)
    {
        if (dto == null) throw new ArgumentNullException(nameof(dto));
        if (dto.Monto <= 0) throw new ArgumentException("El monto debe ser mayor a 0");
        if (string.IsNullOrWhiteSpace(dto.Concepto)) throw new ArgumentException("El concepto es obligatorio");

        var hoy = DateTime.Today;
        if (await IsCajaCerradaAsync(hoy, cancellationToken))
        {
            throw new InvalidOperationException($"La caja del día {hoy:dd/MM/yyyy} ya se encuentra cerrada. No se pueden agregar movimientos.");
        }

        var tipo = dto.Tipo.Trim();
        if (!tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase) && !tipo.Equals("Egreso", StringComparison.OrdinalIgnoreCase))
        {
            tipo = "Ingreso";
        }

        var entidad = new CajaMovimiento
        {
            IdPrestamista = _currentUser.TenantId,
            Fecha = DateTime.Today,
            Tipo = tipo,
            Concepto = dto.Concepto.Trim(),
            Monto = dto.Monto,
            MedioPago = string.IsNullOrWhiteSpace(dto.MedioPago) ? "Efectivo" : dto.MedioPago.Trim(),
            Observaciones = dto.Observaciones?.Trim(),
            FechaCreacion = DateTime.UtcNow
        };

        _context.CajaMovimientos.Add(entidad);
        await _context.SaveChangesAsync(cancellationToken);

        return _mapper.Map<CajaMovimientoDTO>(entidad);
    }

    public async Task<bool> RegistrarTransferenciaAsync(TransferenciaCajasDTO dto, CancellationToken cancellationToken = default)
    {
        if (dto == null) throw new ArgumentNullException(nameof(dto));
        if (dto.Monto <= 0) throw new ArgumentException("El monto de la transferencia debe ser mayor a 0.");
        if (dto.CuentaOrigen.Equals(dto.CuentaDestino, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("La cuenta origen y destino deben ser distintas.");

        var hoy = DateTime.Today;
        if (await IsCajaCerradaAsync(hoy, cancellationToken))
        {
            throw new InvalidOperationException($"La caja del día {hoy:dd/MM/yyyy} ya se encuentra cerrada.");
        }

        using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            var tenantId = _currentUser.TenantId;

            var egreso = new CajaMovimiento
            {
                IdPrestamista = tenantId,
                Fecha = DateTime.Today,
                Tipo = "Egreso",
                Concepto = $"Transferencia Interna hacia {dto.CuentaDestino}",
                Monto = dto.Monto,
                MedioPago = dto.CuentaOrigen,
                Observaciones = dto.Observaciones,
                FechaCreacion = DateTime.UtcNow
            };

            var ingreso = new CajaMovimiento
            {
                IdPrestamista = tenantId,
                Fecha = DateTime.Today,
                Tipo = "Ingreso",
                Concepto = $"Transferencia Interna desde {dto.CuentaOrigen}",
                Monto = dto.Monto,
                MedioPago = dto.CuentaDestino,
                Observaciones = dto.Observaciones,
                FechaCreacion = DateTime.UtcNow
            };

            _context.CajaMovimientos.AddRange(egreso, ingreso);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> EliminarMovimientoManualAsync(int idMovimiento, CancellationToken cancellationToken = default)
    {
        if (idMovimiento <= 0) throw new ArgumentException("ID inválido");

        var mov = await _context.CajaMovimientos
            .FirstOrDefaultAsync(m => m.IdMovimiento == idMovimiento && m.IdPrestamista == _currentUser.TenantId, cancellationToken);

        if (mov == null) throw new ArgumentException("Movimiento no encontrado");

        if (mov.IdPago.HasValue || mov.IdPrestamo.HasValue)
            throw new InvalidOperationException("No se pueden eliminar movimientos generados automáticamente por cobros o préstamos.");

        if (await IsCajaCerradaAsync(mov.Fecha, cancellationToken))
            throw new InvalidOperationException("No se pueden eliminar movimientos de un período con caja cerrada.");

        _context.CajaMovimientos.Remove(mov);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<CierreCajaResponseDTO> EjecutarCierreCajaAsync(CierreCajaRequestDTO dto, CancellationToken cancellationToken = default)
    {
        if (dto == null) throw new ArgumentNullException(nameof(dto));
        if (dto.SaldoFisicoDeclarado < 0) throw new ArgumentException("El saldo físico declarado no puede ser negativo.");

        var fechaCierre = (dto.FechaCierre ?? DateTime.Today).Date;
        var tenantId = _currentUser.TenantId;

        // Verificar si ya existe cierre para esa fecha
        var cierreExistente = await _context.CierresCajas
            .FirstOrDefaultAsync(c => c.IdPrestamista == tenantId && c.FechaCierre.Date == fechaCierre, cancellationToken);

        if (cierreExistente != null && cierreExistente.Estado == "Cerrado")
        {
            throw new InvalidOperationException($"La caja del día {fechaCierre:dd/MM/yyyy} ya se encuentra formalmente cerrada.");
        }

        // Calcular movimientos de efectivo hasta la fecha
        var totalIngresosHistoricos = await _context.CajaMovimientos
            .Where(m => m.IdPrestamista == tenantId
                     && (m.MedioPago == null || m.MedioPago == "" || EF.Functions.Like(m.MedioPago, "%Efectivo%"))
                     && m.Fecha.Date <= fechaCierre
                     && m.Tipo == "Ingreso")
            .SumAsync(m => (decimal?)m.Monto, cancellationToken) ?? 0m;

        var totalEgresosHistoricos = await _context.CajaMovimientos
            .Where(m => m.IdPrestamista == tenantId
                     && (m.MedioPago == null || m.MedioPago == "" || EF.Functions.Like(m.MedioPago, "%Efectivo%"))
                     && m.Fecha.Date <= fechaCierre
                     && m.Tipo == "Egreso")
            .SumAsync(m => (decimal?)m.Monto, cancellationToken) ?? 0m;

        var saldoTeoricoEfectivo = totalIngresosHistoricos - totalEgresosHistoricos;

        var movimientosDelDia = await _context.CajaMovimientos
            .Where(m => m.IdPrestamista == tenantId
                     && (m.MedioPago == null || m.MedioPago == "" || EF.Functions.Like(m.MedioPago, "%Efectivo%"))
                     && m.Fecha.Date == fechaCierre)
            .ToListAsync(cancellationToken);

        var ingresosDia = movimientosDelDia
            .Where(m => m.Tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase))
            .Sum(m => m.Monto);

        var egresosDia = movimientosDelDia
            .Where(m => m.Tipo.Equals("Egreso", StringComparison.OrdinalIgnoreCase))
            .Sum(m => m.Monto);

        var saldoInicialDia = saldoTeoricoEfectivo - (ingresosDia - egresosDia);
        var diferencia = dto.SaldoFisicoDeclarado - saldoTeoricoEfectivo;

        var entidadCierre = cierreExistente ?? new CierreCaja
        {
            IdPrestamista = tenantId,
            FechaCierre = fechaCierre,
            FechaCreacion = DateTime.UtcNow
        };

        entidadCierre.SaldoInicial = saldoInicialDia;
        entidadCierre.TotalIngresos = ingresosDia;
        entidadCierre.TotalEgresos = egresosDia;
        entidadCierre.SaldoTeoricoSistema = saldoTeoricoEfectivo;
        entidadCierre.SaldoFisicoDeclarado = dto.SaldoFisicoDeclarado;
        entidadCierre.Diferencia = diferencia;
        entidadCierre.Estado = "Cerrado";
        entidadCierre.Observaciones = dto.Observaciones;
        entidadCierre.IdUsuarioCierre = _currentUser.PrestamistaId;

        if (cierreExistente == null)
        {
            _context.CierresCajas.Add(entidadCierre);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new CierreCajaResponseDTO
        {
            IdCierre = entidadCierre.IdCierre,
            FechaCierre = entidadCierre.FechaCierre,
            SaldoInicial = entidadCierre.SaldoInicial,
            TotalIngresos = entidadCierre.TotalIngresos,
            TotalEgresos = entidadCierre.TotalEgresos,
            SaldoTeoricoSistema = entidadCierre.SaldoTeoricoSistema,
            SaldoFisicoDeclarado = entidadCierre.SaldoFisicoDeclarado,
            Diferencia = entidadCierre.Diferencia,
            Estado = entidadCierre.Estado,
            Observaciones = entidadCierre.Observaciones,
            FechaCreacion = entidadCierre.FechaCreacion
        };
    }

    public async Task<List<CierreCajaResponseDTO>> GetHistorialCierresAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = _currentUser.TenantId;

        var cierres = await _context.CierresCajas
            .Where(c => c.IdPrestamista == tenantId)
            .OrderByDescending(c => c.FechaCierre)
            .ToListAsync(cancellationToken);

        return cierres.Select(c => new CierreCajaResponseDTO
        {
            IdCierre = c.IdCierre,
            FechaCierre = c.FechaCierre,
            SaldoInicial = c.SaldoInicial,
            TotalIngresos = c.TotalIngresos,
            TotalEgresos = c.TotalEgresos,
            SaldoTeoricoSistema = c.SaldoTeoricoSistema,
            SaldoFisicoDeclarado = c.SaldoFisicoDeclarado,
            Diferencia = c.Diferencia,
            Estado = c.Estado,
            Observaciones = c.Observaciones,
            FechaCreacion = c.FechaCreacion
        }).ToList();
    }

    public async Task<bool> IsCajaCerradaAsync(DateTime fecha, CancellationToken cancellationToken = default)
    {
        var fechaDate = fecha.Date;
        var tenantId = _currentUser.TenantId;

        return await _context.CierresCajas
            .AnyAsync(c => c.IdPrestamista == tenantId
                        && c.FechaCierre.Date == fechaDate
                        && c.Estado == "Cerrado", cancellationToken);
    }

    public async Task<RendicionCobradorResumenDTO> GetRendicionCobradoresAsync(DateTime? fecha = null, CancellationToken cancellationToken = default)
    {
        var targetDate = (fecha ?? DateTime.Today).Date;
        var tenantId = _currentUser.TenantId;

        var pagosDelDia = await _context.Pagos
            .Include(p => p.IdMedioPagoNavigation)
            .Include(p => p.IdCuotaNavigation)
                .ThenInclude(c => c!.IdPrestamoNavigation)
                    .ThenInclude(pr => pr.DniPrestatarioNavigation)
            .Where(p => p.IdCuotaNavigation!.IdPrestamoNavigation.IdPrestamista == tenantId
                     && p.FecPago.Date == targetDate
                     && p.Estado == "Aprobado")
            .OrderByDescending(p => p.IdPago)
            .ToListAsync(cancellationToken);

        var miembros = await _context.Prestamistas
            .Where(p => p.EmpresaId == tenantId || p.Id == tenantId)
            .ToListAsync(cancellationToken);

        var miembrosMap = miembros.ToDictionary(m => m.Id);

        var pagosAgrupados = pagosDelDia
            .GroupBy(p => p.IdUsuarioCobrador ?? tenantId)
            .ToList();

        var rendiciones = new List<RendicionCobradorDTO>();

        foreach (var grupo in pagosAgrupados)
        {
            var cobradorId = grupo.Key;
            miembrosMap.TryGetValue(cobradorId, out var cobrador);

            var totalCobrado = grupo.Sum(p => p.Monto);
            var totalEfectivo = grupo
                .Where(p => (p.IdMedioPagoNavigation?.Descripcion ?? "Efectivo").Contains("Efectivo", StringComparison.OrdinalIgnoreCase))
                .Sum(p => p.Monto);
            var totalDigital = totalCobrado - totalEfectivo;

            var cobrosDtos = _mapper.Map<List<PagoOutputDTO>>(grupo.ToList());

            rendiciones.Add(new RendicionCobradorDTO
            {
                IdCobrador = cobradorId,
                NombreCobrador = cobrador != null ? $"{cobrador.Nombre} {cobrador.Apellido}".Trim() : $"Cobrador #{cobradorId}",
                Usuario = cobrador?.Usuario ?? "N/A",
                Sucursal = cobrador?.Sucursal ?? "Casa Central",
                Fecha = targetDate,
                CantidadCobros = grupo.Count(),
                TotalCobrado = totalCobrado,
                TotalEfectivo = totalEfectivo,
                TotalDigital = totalDigital,
                CobrosDetalle = cobrosDtos
            });
        }

        // Si hay cobradores activos que no cobraron hoy, listarlos con 0 para control total del supervisor
        foreach (var m in miembros.Where(m => (m.Rol == "Cobrador" || m.Rol == "Operador") && m.EsActivo))
        {
            if (!rendiciones.Any(r => r.IdCobrador == m.Id))
            {
                rendiciones.Add(new RendicionCobradorDTO
                {
                    IdCobrador = m.Id,
                    NombreCobrador = $"{m.Nombre} {m.Apellido}".Trim(),
                    Usuario = m.Usuario,
                    Sucursal = m.Sucursal ?? "Casa Central",
                    Fecha = targetDate,
                    CantidadCobros = 0,
                    TotalCobrado = 0,
                    TotalEfectivo = 0,
                    TotalDigital = 0,
                    CobrosDetalle = new List<PagoOutputDTO>()
                });
            }
        }

        rendiciones = rendiciones.OrderByDescending(r => r.TotalCobrado).ToList();

        return new RendicionCobradorResumenDTO
        {
            Fecha = targetDate,
            TotalRecaudadoEquipo = rendiciones.Sum(r => r.TotalCobrado),
            TotalOperacionesEquipo = rendiciones.Sum(r => r.CantidadCobros),
            Rendiciones = rendiciones
        };
    }

    public async Task<EntregaBovedaDTO> RecibirRendicionCobradorAsync(RecepcionBovedaRequestDTO dto, CancellationToken cancellationToken = default)
    {
        if (dto == null) throw new ArgumentNullException(nameof(dto));
        if (dto.IdCobrador <= 0) throw new ArgumentException("Cobrador inválido.");
        if (dto.MontoEfectivoRecibido < 0) throw new ArgumentException("El monto no puede ser negativo.");

        var tenantId = _currentUser.TenantId;
        var supervisorId = _currentUser.PrestamistaId > 0 ? _currentUser.PrestamistaId : tenantId;

        var cobrador = await _context.Prestamistas
            .FirstOrDefaultAsync(p => p.Id == dto.IdCobrador && (p.EmpresaId == tenantId || p.Id == tenantId), cancellationToken);

        if (cobrador == null)
            throw new ArgumentException("Cobrador no encontrado en la empresa.");

        var supervisor = await _context.Prestamistas.FindAsync(new object[] { supervisorId }, cancellationToken);

        // Obtener pagos del cobrador pendientes de traspaso a bóveda
        var pagosPendientes = await _context.Pagos
            .Include(p => p.IdCuotaNavigation)
                .ThenInclude(c => c!.IdPrestamoNavigation)
            .Where(p => p.IdCuotaNavigation!.IdPrestamoNavigation.IdPrestamista == tenantId
                     && p.IdUsuarioCobrador == dto.IdCobrador
                     && p.Estado == "Aprobado"
                     && p.IdEntregaBoveda == null)
            .ToListAsync(cancellationToken);

        var totalRendido = dto.MontoEfectivoRecibido + dto.MontoDigital;
        var nroActa = $"ACTA-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

        // Hash Criptográfico SHA-256 para el Acta
        var rawData = $"{nroActa}|{tenantId}|{dto.IdCobrador}|{supervisorId}|{totalRendido:F2}|{DateTime.UtcNow:O}";
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rawData)));

        using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            var entrega = new EntregaBoveda
            {
                IdEmpresa = tenantId,
                IdCobrador = dto.IdCobrador,
                IdSupervisor = supervisorId,
                NumeroActa = nroActa,
                FechaHora = DateTime.UtcNow,
                MontoEfectivo = dto.MontoEfectivoRecibido,
                MontoDigital = dto.MontoDigital,
                TotalRendido = totalRendido,
                CantidadCobros = pagosPendientes.Count,
                Estado = "Aprobado",
                Observaciones = dto.Observaciones,
                HashComprobante = hash
            };

            _context.EntregasBoveda.Add(entrega);
            await _context.SaveChangesAsync(cancellationToken);

            // Marcar los pagos como rendidos bajo esta acta
            foreach (var p in pagosPendientes)
            {
                p.IdEntregaBoveda = entrega.IdEntrega;
            }

            // Asentar ingreso formal a la Bóveda / Caja Central
            if (dto.MontoEfectivoRecibido > 0)
            {
                _context.CajaMovimientos.Add(new CajaMovimiento
                {
                    IdPrestamista = tenantId,
                    Fecha = DateTime.Today,
                    Tipo = "Ingreso",
                    Concepto = $"Recepción Fondos Bóveda - {nroActa} ({cobrador.Nombre} {cobrador.Apellido})",
                    Monto = dto.MontoEfectivoRecibido,
                    MedioPago = "Efectivo",
                    Observaciones = $"Custodia traspasada a supervisor {supervisor?.Nombre} {supervisor?.Apellido}. Hash: {hash[..12]}...",
                    FechaCreacion = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new EntregaBovedaDTO
            {
                IdEntrega = entrega.IdEntrega,
                NumeroActa = entrega.NumeroActa,
                IdCobrador = entrega.IdCobrador,
                NombreCobrador = $"{cobrador.Nombre} {cobrador.Apellido}".Trim(),
                IdSupervisor = entrega.IdSupervisor,
                NombreSupervisor = supervisor != null ? $"{supervisor.Nombre} {supervisor.Apellido}".Trim() : "Supervisor",
                FechaHora = entrega.FechaHora,
                MontoEfectivo = entrega.MontoEfectivo,
                MontoDigital = entrega.MontoDigital,
                TotalRendido = entrega.TotalRendido,
                CantidadCobros = entrega.CantidadCobros,
                Estado = entrega.Estado,
                Observaciones = entrega.Observaciones,
                HashComprobante = entrega.HashComprobante
            };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<List<EntregaBovedaDTO>> GetEntregasBovedaAsync(DateTime? desde = null, DateTime? hasta = null, CancellationToken cancellationToken = default)
    {
        var tenantId = _currentUser.TenantId;

        var query = _context.EntregasBoveda
            .Include(e => e.Cobrador)
            .Include(e => e.Supervisor)
            .Where(e => e.IdEmpresa == tenantId)
            .AsQueryable();

        if (desde.HasValue)
            query = query.Where(e => e.FechaHora >= desde.Value.Date);

        if (hasta.HasValue)
            query = query.Where(e => e.FechaHora <= hasta.Value.Date.AddDays(1).AddTicks(-1));

        var lista = await query
            .OrderByDescending(e => e.FechaHora)
            .ToListAsync(cancellationToken);

        return lista.Select(e => new EntregaBovedaDTO
        {
            IdEntrega = e.IdEntrega,
            NumeroActa = e.NumeroActa,
            IdCobrador = e.IdCobrador,
            NombreCobrador = e.Cobrador != null ? $"{e.Cobrador.Nombre} {e.Cobrador.Apellido}".Trim() : $"Cobrador #{e.IdCobrador}",
            IdSupervisor = e.IdSupervisor,
            NombreSupervisor = e.Supervisor != null ? $"{e.Supervisor.Nombre} {e.Supervisor.Apellido}".Trim() : $"Supervisor #{e.IdSupervisor}",
            FechaHora = e.FechaHora,
            MontoEfectivo = e.MontoEfectivo,
            MontoDigital = e.MontoDigital,
            TotalRendido = e.TotalRendido,
            CantidadCobros = e.CantidadCobros,
            Estado = e.Estado,
            Observaciones = e.Observaciones,
            HashComprobante = e.HashComprobante
        }).ToList();
    }
}

