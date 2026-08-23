using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations
{
    public class CheckoutService : ICheckoutService
    {
        private readonly PrestaProContext _context;

        public CheckoutService(PrestaProContext context)
        {
            _context = context;
        }

        public async Task<GeneratePaymentLinkResponseDTO> CreatePaymentPreference(GeneratePaymentLinkRequestDTO request, CancellationToken cancellationToken = default)
        {
            var cuota = await _context.Cuotas
                .Include(c => c.IdPrestamoNavigation)
                    .ThenInclude(p => p.DniPrestatarioNavigation)
                .FirstOrDefaultAsync(c => c.IdCuota == request.IdCuota, cancellationToken);

            if (cuota == null)
            {
                throw new ArgumentException("La cuota especificada no existe.");
            }

            var prestamo = cuota.IdPrestamoNavigation;
            var prestatario = prestamo?.DniPrestatarioNavigation;
            var montoPagar = request.Monto > 0 ? request.Monto : (cuota.SaldoPendiente ?? cuota.Monto);

            var externalRef = $"CUOTA-{cuota.IdCuota}-{DateTime.UtcNow.Ticks}";
            var prefId = Guid.NewGuid().ToString("N");

            // Format dynamic QR / checkout string
            var qrString = $"00020101021243650016com.mercadopago0136{prefId}520400005303032540{montoPagar:F2}5802AR5915PRESTAPRO_FINANZAS6007CORDOBA62240520{externalRef}6304";
            var checkoutUrl = $"https://checkout.mercadopago.com.ar/pay/{prefId}?ref={externalRef}";

            return new GeneratePaymentLinkResponseDTO
            {
                PreferenceId = prefId,
                CheckoutUrl = checkoutUrl,
                QrData = qrString,
                ExternalReference = externalRef,
                Monto = montoPagar,
                Moneda = request.Moneda ?? prestamo?.Moneda ?? "ARS"
            };
        }

        public async Task<WebhookProcessResultDTO> ProcessWebhook(WebhookPaymentPayloadDTO payload, CancellationToken cancellationToken = default)
        {
            if (payload == null)
            {
                return new WebhookProcessResultDTO { Success = false, Message = "Payload vacío" };
            }

            var extRef = payload.ExternalReference;
            if (string.IsNullOrWhiteSpace(extRef) || !extRef.StartsWith("CUOTA-"))
            {
                return new WebhookProcessResultDTO { Success = false, Message = "Referencia externa inválida o no reconocida" };
            }

            var parts = extRef.Split('-');
            if (parts.Length < 2 || !int.TryParse(parts[1], out int idCuota))
            {
                return new WebhookProcessResultDTO { Success = false, Message = "No se pudo extraer el ID de cuota de la referencia" };
            }

            var cuota = await _context.Cuotas
                .Include(c => c.IdPrestamoNavigation)
                .FirstOrDefaultAsync(c => c.IdCuota == idCuota, cancellationToken);

            if (cuota == null)
            {
                return new WebhookProcessResultDTO { Success = false, Message = $"Cuota #{idCuota} no encontrada" };
            }

            if (cuota.IdEstado == 2) // Ya saldada
            {
                return new WebhookProcessResultDTO { Success = true, Message = "La cuota ya había sido saldada previamente", IdCuota = idCuota };
            }

            var prestamo = cuota.IdPrestamoNavigation;
            var montoPagar = payload.Amount ?? cuota.SaldoPendiente ?? cuota.Monto;

            // Register Payment
            var pago = new Pago
            {
                IdCuota = cuota.IdCuota,
                Monto = montoPagar,
                FecPago = DateTime.Now,
                Descuento = 0,
                Recargo = 0,
                Cotizacion = 1,
                IdMedioPago = 2, // 2: Transferencia / Cobro Digital
                Estado = "Aprobado"
            };

            _context.Pagos.Add(pago);

            // Update Cuota
            cuota.SaldoPendiente = 0;
            cuota.IdEstado = 2; // Saldada

            // Update Prestamo
            if (prestamo != null)
            {
                prestamo.SaldoRestante = Math.Max(0, prestamo.SaldoRestante - montoPagar);
                var pendientes = await _context.Cuotas.AnyAsync(c => c.IdPrestamo == prestamo.IdPrestamo && c.IdCuota != cuota.IdCuota && c.IdEstado != 2, cancellationToken);
                if (!pendientes)
                {
                    prestamo.IdEstado = 2; // Finalizado
                }

                // Register Cash Movement
                var movCaja = new CajaMovimiento
                {
                    IdPrestamista = prestamo.IdPrestamista,
                    Fecha = DateTime.Now,
                    Tipo = "Ingreso",
                    Concepto = $"Cobro Digital Cuota #{cuota.NroCuota} (Préstamo #{prestamo.IdPrestamo})",
                    Monto = montoPagar,
                    MedioPago = "Transferencia / Pasarela Digital",
                    IdPrestamo = prestamo.IdPrestamo,
                    Observaciones = $"Pago automático por Webhook - Ref: {extRef}",
                    FechaCreacion = DateTime.Now
                };

                _context.CajaMovimientos.Add(movCaja);
            }

            await _context.SaveChangesAsync(cancellationToken);

            return new WebhookProcessResultDTO
            {
                Success = true,
                Message = "Pago procesado y conciliado con éxito",
                IdPago = pago.IdPago,
                IdCuota = cuota.IdCuota
            };
        }
    }
}
