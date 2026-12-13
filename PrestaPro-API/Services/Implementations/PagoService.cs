#nullable enable
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.Core;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Models.Enums;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations
{
    public class PagoService : IPagoService
    {
        private readonly PrestaProContext _context;
        private readonly ICurrentUserService _currentUser;
        private readonly ICalculadoraService _calculadora;

        private const int CUOTA_PENDIENTE = (int)EstadoCuota.Pendiente;
        private const int CUOTA_SALDADA = (int)EstadoCuota.Saldada;
        private const int CUOTA_VENCIDA = (int)EstadoCuota.Vencida;

        private const int PRESTAMO_ACTIVO = (int)EstadoPrestamo.Activo;
        private const int PRESTAMO_FINALIZADO = (int)EstadoPrestamo.Finalizado;
        private const int PRESTAMO_ELIMINADO = (int)EstadoPrestamo.Eliminado;

        private const string PAGO_REGISTRADO = "Aprobado";

        public PagoService(
            PrestaProContext context,
            ICurrentUserService currentUser,
            ICalculadoraService calculadora)
        {
            _context = context;
            _currentUser = currentUser;
            _calculadora = calculadora;
        }

        public async Task<List<Pago>> GetAllPagos(CancellationToken cancellationToken = default)
        {
            return await _context.Pagos
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c!.IdPrestamoNavigation)
                        .ThenInclude(pr => pr.DniPrestatarioNavigation)
                .Where(p => p.IdCuotaNavigation!.IdPrestamoNavigation.IdPrestamista == _currentUser.TenantId)
                .OrderByDescending(p => p.FecPago)
                .ToListAsync(cancellationToken);
        }

        public async Task<Pago> GetPagoById(int id, CancellationToken cancellationToken = default)
        {
            if (id <= 0) throw new ArgumentException("Ingrese un identificador válido.");

            var pago = await _context.Pagos
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c!.IdPrestamoNavigation)
                .FirstOrDefaultAsync(p => p.IdPago == id
                    && p.IdCuotaNavigation!.IdPrestamoNavigation.IdPrestamista == _currentUser.TenantId, cancellationToken);

            if (pago == null) throw new ArgumentException("No se encontró el pago indicado.");

            return pago;
        }

        public async Task<List<Pago>> GetPagoByIdPrestamo(int id, CancellationToken cancellationToken = default)
        {
            if (id <= 0) throw new ArgumentException("Ingrese un identificador válido.");

            return await _context.Pagos
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c!.IdPrestamoNavigation)
                .Where(p => p.IdCuotaNavigation!.IdPrestamo == id
                    && p.IdCuotaNavigation.IdPrestamoNavigation.IdPrestamista == _currentUser.TenantId)
                .OrderByDescending(p => p.FecPago)
                .ToListAsync(cancellationToken);
        }

        public async Task<bool> RegistrarPagoAnticipadoAsync(Pago pago, CancellationToken cancellationToken = default)
        {
            return await NewPago(pago, cancellationToken, mustBeLastPending: true);
        }

        public async Task<List<PagoOutputDTO>> GetPagoConFiltro(string? nombre, int? mes, CancellationToken cancellationToken = default)
        {
            if (mes.HasValue && (mes.Value < 1 || mes.Value > 12))
                throw new ArgumentException("El mes debe estar entre 1 y 12.");

            var query = _context.Pagos
                .AsNoTracking()
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c!.IdPrestamoNavigation)
                        .ThenInclude(pr => pr.DniPrestatarioNavigation)
                .Where(p => p.IdCuotaNavigation!.IdPrestamoNavigation.IdPrestamista == _currentUser.TenantId)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(nombre))
            {
                var terms = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                foreach (var term in terms)
                {
                    query = query.Where(p =>
                        p.IdCuotaNavigation!.IdPrestamoNavigation.DniPrestatarioNavigation!.Nombre.Contains(term) ||
                        p.IdCuotaNavigation.IdPrestamoNavigation.DniPrestatarioNavigation.Apellido.Contains(term) ||
                        p.IdCuotaNavigation.IdPrestamoNavigation.DniPrestatario.ToString().Contains(term));
                }
            }

            if (mes.HasValue)
            {
                query = query.Where(p => p.FecPago.Month == mes.Value);
            }

            var pagos = await query.OrderByDescending(p => p.FecPago).ToListAsync(cancellationToken);
            return pagos.ToDtos();
        }

        public async Task<PagedResult<PagoOutputDTO>> GetPagosPaginadosConFiltro(string? nombre, int? mes, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            if (mes.HasValue && (mes.Value < 1 || mes.Value > 12))
                throw new ArgumentException("El mes debe estar entre 1 y 12.");

            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.Pagos
                .AsNoTracking()
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c!.IdPrestamoNavigation)
                        .ThenInclude(pr => pr.DniPrestatarioNavigation)
                .Where(p => p.IdCuotaNavigation!.IdPrestamoNavigation.IdPrestamista == _currentUser.TenantId)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(nombre))
            {
                var terms = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                foreach (var term in terms)
                {
                    query = query.Where(p =>
                        p.IdCuotaNavigation!.IdPrestamoNavigation.DniPrestatarioNavigation!.Nombre.Contains(term) ||
                        p.IdCuotaNavigation.IdPrestamoNavigation.DniPrestatarioNavigation.Apellido.Contains(term) ||
                        p.IdCuotaNavigation.IdPrestamoNavigation.DniPrestatario.ToString().Contains(term));
                }
            }

            if (mes.HasValue)
            {
                query = query.Where(p => p.FecPago.Month == mes.Value);
            }

            var totalCount = await query.CountAsync(cancellationToken);
            var pagos = await query
                .OrderByDescending(p => p.FecPago)
                .ThenByDescending(p => p.IdPago)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var dtos = pagos.ToDtos();
            return new PagedResult<PagoOutputDTO>(dtos, totalCount, pageNumber, pageSize);
        }

        public async Task<bool> NewPago(Pago pago, CancellationToken cancellationToken = default, bool mustBeLastPending = false)
        {
            using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            try
            {
                if (pago == null) throw new ArgumentNullException(nameof(pago));
                if (pago.IdCuota <= 0) throw new ArgumentException("Ingrese una cuota válida.");
                if (pago.Monto <= 0) throw new ArgumentException("El monto del pago debe ser mayor que cero.");
                if (pago.Cotizacion <= 0) pago.Cotizacion = 1;

                var cuotaObjetivo = await _context.Cuotas
                    .Include(c => c.IdPrestamoNavigation)
                    .FirstOrDefaultAsync(c => c.IdCuota == pago.IdCuota, cancellationToken);

                if (cuotaObjetivo == null)
                    throw new ArgumentException("Número de cuota incorrecto.");

                if (cuotaObjetivo.IdEstado == CUOTA_SALDADA)
                    throw new ArgumentException("La cuota ya se encuentra saldada.");

                var prestamo = cuotaObjetivo.IdPrestamoNavigation;
                if (prestamo == null)
                    throw new InvalidOperationException("La cuota no tiene un préstamo asociado.");

                if (prestamo.IdPrestamista != _currentUser.TenantId)
                    throw new ArgumentException("Número de cuota incorrecto o no pertenece a su empresa.");

                if (prestamo.IdEstado == PRESTAMO_ELIMINADO)
                    throw new ArgumentException("No se pueden registrar pagos de un préstamo eliminado.");

                // Validar si la caja de la fecha del pago ya se encuentra cerrada
                var fechaPagoDate = pago.FecPago.Date;
                var cajaCerrada = await _context.CierresCajas
                    .AnyAsync(c => c.IdPrestamista == _currentUser.TenantId
                                && c.FechaCierre.Date == fechaPagoDate
                                && c.Estado == "Cerrado", cancellationToken);

                if (cajaCerrada)
                {
                    throw new InvalidOperationException($"La caja del día {fechaPagoDate:dd/MM/yyyy} ya se encuentra cerrada. No se pueden asentar cobros retroactivos.");
                }

                if (mustBeLastPending)
                {
                    var ultimaPendiente = await _context.Cuotas
                        .Where(c => c.IdPrestamo == prestamo.IdPrestamo && c.IdEstado == CUOTA_PENDIENTE)
                        .OrderByDescending(c => c.NroCuota)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (ultimaPendiente == null)
                        throw new ArgumentException("No hay cuotas pendientes para cancelar anticipadamente.");

                    if (pago.IdCuota != ultimaPendiente.IdCuota)
                        throw new ArgumentException("Solo se permite pagar anticipadamente la última cuota pendiente.");
                }

                // ==========================================
                // CASCADA DE IMPUTACIÓN CONTABLE FINANCIERA:
                // 1° Punitorios/Mora -> 2° Intereses -> 3° Capital
                // ==========================================
                decimal moraCalculada = 0;
                if (cuotaObjetivo.FecVto.Date < pago.FecPago.Date)
                {
                    var prestamista = await _context.Prestamistas.FindAsync(new object[] { prestamo.IdPrestamista }, cancellationToken);
                    var tasaMora = prestamo.TasaMoraDiaria ?? prestamista?.TasaMoraDiaria ?? 1.0m;
                    var diasGracia = prestamo.DiasGracia ?? prestamista?.DiasGracia ?? 0;
                    moraCalculada = _calculadora.CalcularInteresMoratorio(cuotaObjetivo.Monto, cuotaObjetivo.FecVto, pago.FecPago, tasaMora, diasGracia);
                    var moraCobrada = await _context.ObtenerMoraCobradaAsync(new[] { cuotaObjetivo.IdCuota }, cancellationToken);
                    moraCalculada = Math.Max(0, moraCalculada - moraCobrada.GetValueOrDefault(cuotaObjetivo.IdCuota));
                }

                decimal fondoRestante = pago.Monto;

                // 1° Imputación a Mora
                decimal moraImputada = Math.Min(fondoRestante, moraCalculada);
                fondoRestante -= moraImputada;

                // 2° Imputación a Intereses Compensatorios de la cuota
                decimal interesPendiente = ImputacionFinanciera.InteresPendiente(cuotaObjetivo);
                decimal interesImputado = Math.Min(fondoRestante, interesPendiente);
                fondoRestante -= interesImputado;

                // 3° Imputación a Capital puro
                decimal capitalImputado = fondoRestante;

                pago.MontoMora = moraImputada;
                pago.MontoInteres = interesImputado;
                pago.MontoCapital = capitalImputado;
                pago.IdUsuarioCobrador = _currentUser.PrestamistaId;

                var recargoEfectivo = Math.Max(pago.Recargo, moraImputada);
                var montoAmortizado = pago.Monto + pago.Descuento - recargoEfectivo;

                if (montoAmortizado <= 0 && pago.Monto <= 0)
                     throw new InvalidOperationException("El pago neto (ajustado por descuentos/recargos) no reduce la deuda.");

                var saldoActualCuota = cuotaObjetivo.SaldoPendiente ?? cuotaObjetivo.Monto;
                decimal excedenteSaldoAFavor = 0;
                if (montoAmortizado > saldoActualCuota)
                {
                    excedenteSaldoAFavor = montoAmortizado - saldoActualCuota;
                    montoAmortizado = saldoActualCuota;

                    var prestatario = await _context.Prestatarios.FindAsync(new object[] { prestamo.IdPrestamista, prestamo.DniPrestatario }, cancellationToken);
                    if (prestatario != null)
                    {
                        prestatario.SaldoAFavor += excedenteSaldoAFavor;
                    }
                    pago.SaldoAFavorGenerado = excedenteSaldoAFavor;
                    pago.MontoCapital = Math.Max(0, capitalImputado - excedenteSaldoAFavor);
                }

                // Actualizar saldo de cuota
                cuotaObjetivo.SaldoPendiente = Math.Max(0, saldoActualCuota - montoAmortizado);

                if (cuotaObjetivo.SaldoPendiente <= 0)
                {
                    cuotaObjetivo.IdEstado = CUOTA_SALDADA;
                    cuotaObjetivo.SaldoPendiente = 0;
                }
                else if (cuotaObjetivo.IdEstado != CUOTA_VENCIDA)
                {
                    cuotaObjetivo.IdEstado = CUOTA_PENDIENTE;
                }

                prestamo.SaldoRestante -= montoAmortizado;

                if (prestamo.SaldoRestante <= 0)
                {
                    prestamo.SaldoRestante = 0;

                    var quedanPendientes = await _context.Cuotas.AnyAsync(c =>
                        c.IdPrestamo == prestamo.IdPrestamo &&
                        c.IdCuota != cuotaObjetivo.IdCuota &&
                        c.IdEstado != CUOTA_SALDADA, cancellationToken);

                    if (!quedanPendientes && cuotaObjetivo.IdEstado == CUOTA_SALDADA)
                        prestamo.IdEstado = PRESTAMO_FINALIZADO;
                }
                else
                {
                    if (prestamo.IdEstado == PRESTAMO_FINALIZADO)
                        prestamo.IdEstado = PRESTAMO_ACTIVO;
                }

                pago.Estado = PAGO_REGISTRADO;
                pago.Saldo = cuotaObjetivo.SaldoPendiente ?? 0;

                await _context.Pagos.AddAsync(pago, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                // Registro automático de Ingreso en Caja
                var medioPagoDesc = (await _context.MediosDePagos.FindAsync(new object[] { pago.IdMedioPago }, cancellationToken))?.Descripcion ?? "Efectivo";

                _context.CajaMovimientos.Add(new CajaMovimiento
                {
                    IdPrestamista = prestamo.IdPrestamista,
                    Fecha = pago.FecPago.Date,
                    Tipo = "Ingreso",
                    Concepto = $"Cobro Cuota #{cuotaObjetivo.NroCuota} (Préstamo #{prestamo.IdPrestamo})",
                    Monto = pago.Monto,
                    MedioPago = medioPagoDesc,
                    IdPrestamo = prestamo.IdPrestamo,
                    IdPago = pago.IdPago,
                    FechaCreacion = DateTime.UtcNow
                });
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

        public async Task<bool> UpdatePago(int id, string estado, CancellationToken cancellationToken = default)
        {
            if (id <= 0) throw new ArgumentException("Ingrese un identificador válido.");
            if (string.IsNullOrWhiteSpace(estado)) throw new ArgumentException("Ingrese un estado válido.");

            if (estado.Equals("Anulado", StringComparison.OrdinalIgnoreCase) ||
                estado.Equals("Cancelado", StringComparison.OrdinalIgnoreCase) ||
                estado.Equals("Rechazado", StringComparison.OrdinalIgnoreCase))
            {
                return await AnularPagoAsync(id, $"Cambio de estado a {estado}", cancellationToken);
            }

            var pago = await _context.Pagos
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c!.IdPrestamoNavigation)
                .FirstOrDefaultAsync(p => p.IdPago == id
                    && p.IdCuotaNavigation!.IdPrestamoNavigation.IdPrestamista == _currentUser.TenantId, cancellationToken);
            if (pago == null) throw new ArgumentException("No se encontró el pago indicado.");

            pago.Estado = estado;
            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<bool> AnularPagoAsync(int id, string motivo = "Anulación de pago", CancellationToken cancellationToken = default)
        {
            if (id <= 0) throw new ArgumentException("Ingrese un identificador válido.");

            using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                var pago = await _context.Pagos
                    .Include(p => p.IdCuotaNavigation)
                        .ThenInclude(c => c!.IdPrestamoNavigation)
                    .FirstOrDefaultAsync(p => p.IdPago == id
                        && p.IdCuotaNavigation!.IdPrestamoNavigation.IdPrestamista == _currentUser.TenantId, cancellationToken);

                if (pago == null) throw new ArgumentException("No se encontró el pago indicado.");

                if (pago.Estado.Equals("Anulado", StringComparison.OrdinalIgnoreCase) ||
                    pago.Estado.Equals("Cancelado", StringComparison.OrdinalIgnoreCase) ||
                    pago.Estado.Equals("Rechazado", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("El pago ya se encuentra anulado o cancelado.");
                }

                var cuota = pago.IdCuotaNavigation ?? throw new InvalidOperationException("El pago no tiene una cuota asociada.");
                var prestamo = cuota.IdPrestamoNavigation;

                var montoAmortizado = pago.Monto + pago.Descuento - pago.Recargo;
                if (montoAmortizado > 0)
                {
                    var nuevoSaldoCuota = (cuota.SaldoPendiente ?? 0) + montoAmortizado;
                    if (nuevoSaldoCuota > cuota.Monto)
                    {
                        nuevoSaldoCuota = cuota.Monto;
                    }
                    cuota.SaldoPendiente = nuevoSaldoCuota;

                    if (cuota.FecVto.Date < DateTime.Today)
                    {
                        cuota.IdEstado = 3; // Vencida
                    }
                    else
                    {
                        cuota.IdEstado = CUOTA_PENDIENTE; // 1 = Pendiente
                    }

                    prestamo.SaldoRestante += montoAmortizado;

                    if (prestamo.IdEstado == PRESTAMO_FINALIZADO)
                    {
                        prestamo.IdEstado = PRESTAMO_ACTIVO;
                    }
                }

                pago.Estado = "Anulado";
                pago.Observaciones = string.IsNullOrWhiteSpace(pago.Observaciones)
                    ? $"[ANULADO] {motivo}"
                    : $"{pago.Observaciones} | [ANULADO] {motivo}";

                var medioPagoDesc = (await _context.MediosDePagos.FindAsync(new object[] { pago.IdMedioPago }, cancellationToken))?.Descripcion ?? "Efectivo";

                _context.CajaMovimientos.Add(new CajaMovimiento
                {
                    IdPrestamista = prestamo.IdPrestamista,
                    Fecha = DateTime.Today,
                    Tipo = "Egreso",
                    Concepto = $"Reversión por Anulación Pago #{pago.IdPago} (Cuota #{cuota.NroCuota})",
                    Monto = pago.Monto,
                    MedioPago = medioPagoDesc,
                    IdPrestamo = prestamo.IdPrestamo,
                    IdPago = pago.IdPago,
                    Observaciones = motivo,
                    FechaCreacion = DateTime.UtcNow
                });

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

        public async Task<PagoCascadaResponseDTO> RegistrarPagoCascadaAsync(PagoCascadaRequestDTO dto, CancellationToken cancellationToken = default)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));
            if (dto.IdPrestamo <= 0) throw new ArgumentException("El identificador del préstamo es inválido.");
            if (dto.MontoTotal <= 0) throw new ArgumentException("El monto a cobrar debe ser mayor que cero.");

            var fechaPago = (dto.FechaPago ?? DateTime.Today).Date;

            // Validar si la caja de la fecha del pago se encuentra cerrada
            var cajaCerrada = await _context.CierresCajas
                .AnyAsync(c => c.IdPrestamista == _currentUser.TenantId
                            && c.FechaCierre.Date == fechaPago
                            && c.Estado == "Cerrado", cancellationToken);

            if (cajaCerrada)
            {
                throw new InvalidOperationException($"La caja del día {fechaPago:dd/MM/yyyy} ya se encuentra cerrada. No se pueden asentar cobros.");
            }

            var prestamo = await _context.Prestamos
                .Include(p => p.Cuota)
                .Include(p => p.DniPrestatarioNavigation)
                .FirstOrDefaultAsync(p => p.IdPrestamo == dto.IdPrestamo && p.IdPrestamista == _currentUser.TenantId, cancellationToken);

            if (prestamo == null) throw new ArgumentException("El préstamo indicado no existe o no pertenece a su empresa.");
            if (prestamo.IdEstado == PRESTAMO_FINALIZADO) throw new InvalidOperationException("El préstamo ya se encuentra completamente finalizado.");
            if (prestamo.IdEstado == PRESTAMO_ELIMINADO) throw new InvalidOperationException("No se pueden registrar pagos en un préstamo eliminado.");

            var cuotasPendientes = prestamo.Cuota
                .Where(c => c.IdEstado != CUOTA_SALDADA)
                .OrderBy(c => c.NroCuota)
                .ToList();

            if (!cuotasPendientes.Any())
                throw new InvalidOperationException("No hay cuotas pendientes para cobrar en este préstamo.");

            var prestamista = await _context.Prestamistas.FindAsync(new object[] { prestamo.IdPrestamista }, cancellationToken);
            var tasaMora = prestamo.TasaMoraDiaria ?? prestamista?.TasaMoraDiaria ?? 1.0m;
            var diasGracia = prestamo.DiasGracia ?? prestamista?.DiasGracia ?? 0;

            await _context.ValidarLimiteEfectivoCobradorAsync(
                prestamo.IdPrestamista,
                _currentUser.PrestamistaId,
                dto.IdMedioPago > 0 ? dto.IdMedioPago : 1,
                dto.MontoTotal,
                cancellationToken);

            using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                decimal fondoRestante = dto.MontoTotal;
                decimal totalMora = 0;
                decimal totalInteres = 0;
                decimal totalCapital = 0;
                int cuotasCanceladas = 0;
                int cuotasParciales = 0;
                var detallePagos = new List<PagoDetalleCascadaDTO>();
                var pagosCreados = new List<Pago>();
                var moraCobradaPorCuota = await _context.ObtenerMoraCobradaAsync(cuotasPendientes.Select(c => c.IdCuota), cancellationToken);

                foreach (var cuota in cuotasPendientes)
                {
                    if (fondoRestante <= 0) break;

                    var saldoCuota = cuota.SaldoPendiente ?? cuota.Monto;

                    // Calcular mora si la cuota está vencida respecto a la fecha del cobro
                    decimal moraCalculada = 0;
                    if (cuota.FecVto.Date < fechaPago)
                    {
                        moraCalculada = Math.Max(0, _calculadora.CalcularInteresMoratorio(cuota.Monto, cuota.FecVto, fechaPago, tasaMora, diasGracia)
                            - moraCobradaPorCuota.GetValueOrDefault(cuota.IdCuota));
                    }

                    var totalRequeridoCuota = saldoCuota + moraCalculada;
                    var montoAplicado = Math.Min(fondoRestante, totalRequeridoCuota);

                    if (montoAplicado <= 0) break;

                    // Imputación en Cascada: 1° Mora -> 2° Interés Compensatorio -> 3° Capital
                    decimal moraImputada = Math.Min(montoAplicado, moraCalculada);
                    decimal netoParaCuota = montoAplicado - moraImputada;

                    var (interesImputado, capitalImputado) = ImputacionFinanciera.ImputarInteresYCapital(cuota, netoParaCuota);

                    // Actualizar saldo de la cuota
                    var nuevoSaldoCuota = Math.Max(0, saldoCuota - netoParaCuota);
                    cuota.SaldoPendiente = nuevoSaldoCuota;

                    bool cuotaSaldada = nuevoSaldoCuota == 0;
                    if (cuotaSaldada)
                    {
                        cuota.IdEstado = CUOTA_SALDADA;
                        cuotasCanceladas++;
                    }
                    else
                    {
                        if (cuota.IdEstado != CUOTA_VENCIDA) cuota.IdEstado = CUOTA_PENDIENTE;
                        cuotasParciales++;
                    }

                    var nuevoPago = new Pago
                    {
                        IdCuota = cuota.IdCuota,
                        IdMedioPago = dto.IdMedioPago > 0 ? dto.IdMedioPago : 1,
                        Monto = montoAplicado,
                        FecPago = fechaPago,
                        Estado = PAGO_REGISTRADO,
                        Saldo = nuevoSaldoCuota,
                        MontoMora = moraImputada,
                        MontoInteres = interesImputado,
                        MontoCapital = capitalImputado,
                        IdUsuarioCobrador = _currentUser.PrestamistaId,
                        Observaciones = string.IsNullOrWhiteSpace(dto.Observaciones)
                            ? $"Cobro Inteligente en Cascada - Cuota #{cuota.NroCuota}"
                            : dto.Observaciones
                    };

                    await _context.Pagos.AddAsync(nuevoPago, cancellationToken);
                    pagosCreados.Add(nuevoPago);

                    fondoRestante -= montoAplicado;
                    totalMora += moraImputada;
                    totalInteres += interesImputado;
                    totalCapital += capitalImputado;

                    detallePagos.Add(new PagoDetalleCascadaDTO
                    {
                        IdCuota = cuota.IdCuota,
                        NroCuota = cuota.NroCuota,
                        MontoAplicado = montoAplicado,
                        MoraImputada = moraImputada,
                        InteresImputado = interesImputado,
                        CapitalImputado = capitalImputado,
                        SaldoRestanteCuota = nuevoSaldoCuota,
                        CuotaTotalmenteSaldada = cuotaSaldada
                    });
                }

                await _context.SaveChangesAsync(cancellationToken);

                // Asignar IDs generados de pagos en la respuesta
                for (int i = 0; i < pagosCreados.Count; i++)
                {
                    detallePagos[i].IdPago = pagosCreados[i].IdPago;
                }

                // Recalcular saldo total restante del préstamo
                var nuevoSaldoRestante = prestamo.Cuota
                    .Where(c => c.IdEstado != CUOTA_SALDADA)
                    .Sum(c => c.SaldoPendiente ?? c.Monto);

                prestamo.SaldoRestante = Math.Max(0, nuevoSaldoRestante);

                bool prestamoFinalizado = nuevoSaldoRestante <= 0 && prestamo.Cuota.All(c => c.IdEstado == CUOTA_SALDADA);
                if (prestamoFinalizado)
                {
                    prestamo.IdEstado = PRESTAMO_FINALIZADO;
                }

                // Si quedó fondo excedente y el préstamo ya no tiene deuda, registrarlo en la billetera del cliente
                if (fondoRestante > 0)
                {
                    var prestatario = await _context.Prestatarios.FindAsync(new object[] { prestamo.IdPrestamista, prestamo.DniPrestatario }, cancellationToken);
                    if (prestatario != null)
                    {
                        prestatario.SaldoAFavor += fondoRestante;
                    }
                    var ultimoPago = pagosCreados.LastOrDefault();
                    if (ultimoPago != null)
                    {
                        ultimoPago.SaldoAFavorGenerado += fondoRestante;
                    }
                }

                var medioPagoDesc = (await _context.MediosDePagos.FindAsync(new object[] { dto.IdMedioPago > 0 ? dto.IdMedioPago : 1 }, cancellationToken))?.Descripcion ?? "Efectivo";
                var montoTotalRealAbonado = dto.MontoTotal;

                // Asentar movimiento consolidado en Caja
                var primerPago = pagosCreados.FirstOrDefault();
                _context.CajaMovimientos.Add(new CajaMovimiento
                {
                    IdPrestamista = prestamo.IdPrestamista,
                    Fecha = fechaPago,
                    Tipo = "Ingreso",
                    Concepto = $"Cobro Cascada Préstamo #{prestamo.IdPrestamo} ({cuotasCanceladas} canceladas, {cuotasParciales} parciales) - {prestamo.DniPrestatarioNavigation?.Nombre} {prestamo.DniPrestatarioNavigation?.Apellido}",
                    Monto = montoTotalRealAbonado,
                    MedioPago = medioPagoDesc,
                    IdPrestamo = prestamo.IdPrestamo,
                    IdPago = primerPago?.IdPago,
                    Observaciones = $"Cobro automático en cascada. Mora: ${totalMora:N2} | Interés: ${totalInteres:N2} | Capital: ${totalCapital:N2}",
                    FechaCreacion = DateTime.UtcNow
                });

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new PagoCascadaResponseDTO
                {
                    IdPrestamo = prestamo.IdPrestamo,
                    MontoTotalAbonado = montoTotalRealAbonado,
                    MontoMoraTotal = totalMora,
                    MontoInteresTotal = totalInteres,
                    MontoCapitalTotal = totalCapital,
                    CuotasCanceladasCount = cuotasCanceladas,
                    CuotasParcialesCount = cuotasParciales,
                    SaldoRestantePrestamo = prestamo.SaldoRestante,
                    PrestamoFinalizado = prestamoFinalizado,
                    DetallePagos = detallePagos,
                    Mensaje = prestamoFinalizado
                        ? "¡Cobro en cascada completado exitosamente! El préstamo ha quedado totalmente finalizado."
                        : $"Cobro en cascada registrado. Se cancelaron {cuotasCanceladas} cuota(s) y {cuotasParciales} parcial(es)."
                };
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
    }
}

