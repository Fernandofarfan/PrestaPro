using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.Core;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations
{
    public class RutaCobranzaService : IRutaCobranzaService
    {
        private readonly PrestaProContext _context;
        private readonly ICurrentUserService _currentUser;

        public RutaCobranzaService(PrestaProContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<List<RutaCobroItemDTO>> GetHojaDeRuta(DateTime? fecha = null, int? frecuencia = null, CancellationToken cancellationToken = default)
        {
            var targetDate = (fecha ?? DateTime.Today).Date;
            var tenantId = _currentUser.TenantId;

            var query = _context.Cuotas
                .Include(c => c.IdPrestamoNavigation)
                    .ThenInclude(p => p.DniPrestatarioNavigation)
                .Where(c => c.IdPrestamoNavigation.IdPrestamista == tenantId &&
                            c.IdPrestamoNavigation.IdEstado == 1 && // Activo
                            c.IdEstado != 2) // No pagada
                .AsQueryable();

            if (frecuencia.HasValue && frecuencia.Value > 0)
            {
                query = query.Where(c => c.IdPrestamoNavigation.FrecuenciaPago == frecuencia.Value);
            }

            // Bring pending installments that are due up to targetDate (or all active if needed)
            var cuotas = await query
                .Where(c => c.FecVto <= targetDate.AddDays(7)) // Vencidas o que vencen en los próximos 7 días
                .OrderBy(c => c.FecVto)
                .ThenBy(c => c.IdPrestamoNavigation.DniPrestatarioNavigation!.Domicilio)
                .ToListAsync(cancellationToken);

            return cuotas.Select(c => new RutaCobroItemDTO
            {
                IdCuota = c.IdCuota,
                IdPrestamo = c.IdPrestamo,
                NroCuota = c.NroCuota,
                TotalCuotas = c.IdPrestamoNavigation.CantidadCtas,
                MontoCuota = c.Monto,
                SaldoPendiente = c.SaldoPendiente ?? c.Monto,
                FecVto = c.FecVto,
                IdEstadoCuota = c.IdEstado,
                DniPrestatario = c.IdPrestamoNavigation.DniPrestatario,
                NombrePrestatario = $"{c.IdPrestamoNavigation.DniPrestatarioNavigation!.Nombre} {c.IdPrestamoNavigation.DniPrestatarioNavigation!.Apellido}".Trim(),
                Telefono = c.IdPrestamoNavigation.DniPrestatarioNavigation.Telefono,
                Domicilio = c.IdPrestamoNavigation.DniPrestatarioNavigation.Domicilio,
                FrecuenciaPago = c.IdPrestamoNavigation.FrecuenciaPago,
                Moneda = c.IdPrestamoNavigation.Moneda,
                EstaVencida = c.FecVto < DateTime.Today
            }).ToList();
        }

        public async Task<CobroExpressResponseDTO> RegistrarCobroExpress(CobroExpressRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (request == null || request.IdCuota <= 0 || request.Monto <= 0)
            {
                throw new ArgumentException("Datos de cobro express inválidos.");
            }

            var tenantId = _currentUser.TenantId;

            var cuota = await _context.Cuotas
                .Include(c => c.IdPrestamoNavigation)
                    .ThenInclude(p => p.DniPrestatarioNavigation)
                .FirstOrDefaultAsync(c => c.IdCuota == request.IdCuota && 
                                          c.IdPrestamoNavigation.IdPrestamista == tenantId, cancellationToken);

            if (cuota == null)
            {
                throw new ArgumentException("Cuota no encontrada.");
            }

            if (cuota.IdEstado == 2)
            {
                throw new InvalidOperationException("La cuota ya se encuentra saldada.");
            }

            var prestamo = cuota.IdPrestamoNavigation;
            var saldoActual = cuota.SaldoPendiente ?? cuota.Monto;
            var montoCobrado = Math.Min(request.Monto, saldoActual);

            var cobradorId = _currentUser.PrestamistaId > 0 ? _currentUser.PrestamistaId : tenantId;

            await _context.ValidarLimiteEfectivoCobradorAsync(
                tenantId,
                cobradorId,
                request.IdMedioPago > 0 ? request.IdMedioPago : 1,
                montoCobrado,
                cancellationToken);

            var rawProof = $"PAGO|{cuota.IdCuota}|{montoCobrado:F2}|{DateTime.UtcNow:O}|{request.Latitud}|{request.Longitud}";
            var proofHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rawProof)));
            var (interesImputado, capitalImputado) = ImputacionFinanciera.ImputarInteresYCapital(cuota, montoCobrado);

            // Create Pago
            var pago = new Pago
            {
                IdCuota = cuota.IdCuota,
                Monto = montoCobrado,
                FecPago = DateTime.Now,
                Descuento = 0,
                Recargo = 0,
                Cotizacion = 1,
                IdMedioPago = request.IdMedioPago > 0 ? request.IdMedioPago : 1, // 1: Efectivo
                Estado = "Aprobado",
                IdUsuarioCobrador = cobradorId,
                Latitud = request.Latitud,
                Longitud = request.Longitud,
                HashComprobante = proofHash,
                MontoInteres = interesImputado,
                MontoCapital = capitalImputado,
                Observaciones = request.Observaciones ?? "Cobro express en ruta de calle"
            };
            _context.Pagos.Add(pago);

            // Update Cuota
            var nuevoSaldo = saldoActual - montoCobrado;
            cuota.SaldoPendiente = nuevoSaldo;
            if (nuevoSaldo <= 0)
            {
                cuota.IdEstado = 2; // Saldada
                cuota.SaldoPendiente = 0;
            }

            // Update Prestamo
            prestamo.SaldoRestante = Math.Max(0, prestamo.SaldoRestante - montoCobrado);
            var quedanCuotas = await _context.Cuotas.AnyAsync(c => c.IdPrestamo == prestamo.IdPrestamo && c.IdCuota != cuota.IdCuota && c.IdEstado != 2, cancellationToken);
            if (!quedanCuotas && cuota.IdEstado == 2)
            {
                prestamo.IdEstado = 2; // Finalizado
            }

            // Register in Cash Management
            var movCaja = new CajaMovimiento
            {
                IdPrestamista = tenantId,
                Fecha = DateTime.Now,
                Tipo = "Ingreso",
                Concepto = $"Cobranza en Calle Cuota #{cuota.NroCuota} ({prestamo.DniPrestatarioNavigation?.Nombre} {prestamo.DniPrestatarioNavigation?.Apellido})",
                Monto = montoCobrado,
                MedioPago = request.IdMedioPago == 1 ? "Efectivo" : "Transferencia",
                IdPrestamo = prestamo.IdPrestamo,
                PagoNavigation = pago,
                Observaciones = request.Observaciones ?? "Cobro express en ruta de calle (GPS registrado)",
                FechaCreacion = DateTime.UtcNow
            };
            _context.CajaMovimientos.Add(movCaja);

            await _context.SaveChangesAsync(cancellationToken);

            return new CobroExpressResponseDTO
            {
                Success = true,
                Mensaje = "Cobro registrado correctamente con prueba criptográfica.",
                IdPago = pago.IdPago,
                IdCuota = cuota.IdCuota,
                MontoPagado = montoCobrado,
                SaldoRestante = nuevoSaldo,
                HashComprobante = proofHash
            };
        }

        public async Task<bool> RegistrarVisitaFallida(RegistrarVisitaFallidaDTO request, CancellationToken cancellationToken = default)
        {
            if (request == null || request.IdCuota <= 0) throw new ArgumentException("Datos de visita inválidos.");

            var tenantId = _currentUser.TenantId;
            var cuota = await _context.Cuotas
                .Include(c => c.IdPrestamoNavigation)
                    .ThenInclude(p => p.DniPrestatarioNavigation)
                .FirstOrDefaultAsync(c => c.IdCuota == request.IdCuota && c.IdPrestamoNavigation.IdPrestamista == tenantId, cancellationToken);

            if (cuota == null) throw new ArgumentException("Cuota no encontrada.");

            var prestamo = cuota.IdPrestamoNavigation;
            var prestatario = prestamo?.DniPrestatarioNavigation;

            // Log de notificación / auditoría de visita
            var log = new NotificacionLog
            {
                IdPrestamista = tenantId,
                Fecha = DateTime.UtcNow,
                Dni = prestatario?.Dni ?? prestamo!.DniPrestatario,
                NombrePrestatario = prestatario != null ? $"{prestatario.Nombre} {prestatario.Apellido}".Trim() : "Cliente",
                Telefono = prestatario?.Telefono ?? "",
                Canal = "VisitaPresencial",
                TipoPlantilla = "VisitaFallida",
                Mensaje = $"[VISITA REGISTRADA] Motivo: {request.Motivo}. " + 
                          (request.FechaPromesaPago.HasValue ? $"Promesa de pago: {request.FechaPromesaPago.Value:dd/MM/yyyy}. " : "") +
                          (request.Latitud.HasValue ? $"GPS: ({request.Latitud:F4}, {request.Longitud:F4}). " : "") +
                          (request.Observaciones ?? ""),
                Estado = "Registrado"
            };

            _context.NotificacionLogs.Add(log);
            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
