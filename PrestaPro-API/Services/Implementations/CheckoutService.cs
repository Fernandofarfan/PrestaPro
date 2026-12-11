using System;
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
        private static readonly string[] EstadosAprobados = { "approved", "accredited", "aprobado", "paid" };

        private readonly PrestaProContext _context;
        private readonly IPagoOnlineService _pagoOnlineService;

        public CheckoutService(PrestaProContext context, IPagoOnlineService? pagoOnlineService = null)
        {
            _context = context;
            _pagoOnlineService = pagoOnlineService ?? new PagoOnlineService(context);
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

            if (!string.IsNullOrWhiteSpace(payload.Status) &&
                Array.IndexOf(EstadosAprobados, payload.Status.Trim().ToLowerInvariant()) < 0)
            {
                return new WebhookProcessResultDTO { Success = false, Message = $"El pago informado no está aprobado (estado: {payload.Status})." };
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

            if (payload.Amount.HasValue && payload.Amount.Value <= 0)
            {
                return new WebhookProcessResultDTO { Success = false, Message = "El monto informado debe ser mayor que cero.", IdCuota = idCuota };
            }

            var cuota = await _context.Cuotas.AsNoTracking().FirstOrDefaultAsync(c => c.IdCuota == idCuota, cancellationToken);
            if (cuota == null)
            {
                return new WebhookProcessResultDTO { Success = false, Message = $"Cuota #{idCuota} no encontrada" };
            }

            var montoPagar = payload.Amount ?? cuota.SaldoPendiente ?? cuota.Monto;
            var resultado = await _pagoOnlineService.ProcesarPagoOnlineAsync(idCuota, montoPagar, "Transferencia / Pasarela Digital", extRef);

            return new WebhookProcessResultDTO
            {
                Success = resultado.Exitoso,
                Message = resultado.Mensaje,
                IdPago = resultado.IdPago,
                IdCuota = idCuota
            };
        }
    }
}
