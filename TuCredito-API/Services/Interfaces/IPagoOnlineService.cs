using System.Threading.Tasks;
using TuCredito.DTOs;

namespace TuCredito.Services.Interfaces;

public interface IPagoOnlineService
{
    Task<GenerarCobroOnlineResponseDto> GenerarCobroOnlineAsync(int prestamistaId, GenerarCobroOnlineRequestDto request);
    Task<WebhookProcessResultDto> ProcesarPagoOnlineAsync(int idCuota, decimal monto, string medioPago, string? externalReference);
    Task<WebhookProcessResultDto> ProcesarWebhookMercadoPagoAsync(MercadoPagoWebhookPayload payload);
}
