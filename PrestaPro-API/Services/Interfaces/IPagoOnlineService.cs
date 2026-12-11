using System.Threading.Tasks;
using PrestaPro.DTOs;

namespace PrestaPro.Services.Interfaces;

public interface IPagoOnlineService
{
    Task<GenerarCobroOnlineResponseDto> GenerarCobroOnlineAsync(int prestamistaId, GenerarCobroOnlineRequestDto request);
    Task<WebhookProcessResultDto> ProcesarPagoOnlineAsync(int idCuota, decimal monto, string medioPago, string? externalReference, int? tenantId = null);
    Task<WebhookProcessResultDto> ProcesarWebhookMercadoPagoAsync(MercadoPagoWebhookPayload payload);
}
