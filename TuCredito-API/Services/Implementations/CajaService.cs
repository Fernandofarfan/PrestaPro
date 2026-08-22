using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TuCredito.DTOs;
using TuCredito.Models;
using TuCredito.Security;
using TuCredito.Services.Interfaces;

namespace TuCredito.Services.Implementations;

public class CajaService : ICajaService
{
    private readonly TuCreditoContext _context;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;

    public CajaService(TuCreditoContext context, IMapper mapper, ICurrentUserService currentUser)
    {
        _context = context;
        _mapper = mapper;
        _currentUser = currentUser;
    }

    public async Task<ResumenCajaDTO> GetResumenCajaAsync(DateTime? fecha = null, CancellationToken cancellationToken = default)
    {
        var targetDate = (fecha ?? DateTime.Today).Date;

        var prestamistaId = _currentUser.PrestamistaId;

        var todosMovimientos = await _context.CajaMovimientos
            .Where(m => m.IdPrestamista == prestamistaId)
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.IdMovimiento)
            .ToListAsync(cancellationToken);

        var totalIngresosHistoricos = todosMovimientos
            .Where(m => m.Tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase))
            .Sum(m => m.Monto);

        var totalEgresosHistoricos = todosMovimientos
            .Where(m => m.Tipo.Equals("Egreso", StringComparison.OrdinalIgnoreCase))
            .Sum(m => m.Monto);

        var saldoTotal = totalIngresosHistoricos - totalEgresosHistoricos;

        var saldoEfectivo = todosMovimientos
            .Where(m => (m.MedioPago ?? "Efectivo").Contains("Efectivo", StringComparison.OrdinalIgnoreCase))
            .Sum(m => m.Tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase) ? m.Monto : -m.Monto);

        var saldoBilleteras = todosMovimientos
            .Where(m => (m.MedioPago ?? "").Contains("Mercado", StringComparison.OrdinalIgnoreCase) ||
                        (m.MedioPago ?? "").Contains("Billetera", StringComparison.OrdinalIgnoreCase) ||
                        (m.MedioPago ?? "").Contains("Virtual", StringComparison.OrdinalIgnoreCase) ||
                        (m.MedioPago ?? "").Contains("CVU", StringComparison.OrdinalIgnoreCase))
            .Sum(m => m.Tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase) ? m.Monto : -m.Monto);

        var saldoBancos = saldoTotal - saldoEfectivo - saldoBilleteras;

        var movimientosDelDia = todosMovimientos
            .Where(m => m.Fecha.Date == targetDate)
            .ToList();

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
            MovimientosRecientes = _mapper.Map<List<CajaMovimientoDTO>>(todosMovimientos.Take(50).ToList())
        };
    }

    public async Task<List<CajaMovimientoDTO>> GetMovimientosAsync(DateTime? desde = null, DateTime? hasta = null, string? tipo = null, CancellationToken cancellationToken = default)
    {
        var prestamistaId = _currentUser.PrestamistaId;

        var query = _context.CajaMovimientos
            .Where(m => m.IdPrestamista == prestamistaId)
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

        var tipo = dto.Tipo.Trim();
        if (!tipo.Equals("Ingreso", StringComparison.OrdinalIgnoreCase) && !tipo.Equals("Egreso", StringComparison.OrdinalIgnoreCase))
        {
            tipo = "Ingreso";
        }

        var entidad = new CajaMovimiento
        {
            IdPrestamista = _currentUser.PrestamistaId,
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

        using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        try
        {
            var prestamistaId = _currentUser.PrestamistaId;

            var egreso = new CajaMovimiento
            {
                IdPrestamista = prestamistaId,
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
                IdPrestamista = prestamistaId,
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
            .FirstOrDefaultAsync(m => m.IdMovimiento == idMovimiento && m.IdPrestamista == _currentUser.PrestamistaId, cancellationToken);

        if (mov == null) throw new ArgumentException("Movimiento no encontrado");

        if (mov.IdPago.HasValue || mov.IdPrestamo.HasValue)
            throw new InvalidOperationException("No se pueden eliminar movimientos generados automáticamente por cobros o préstamos.");

        _context.CajaMovimientos.Remove(mov);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
