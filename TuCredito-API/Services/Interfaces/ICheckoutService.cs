using System.Threading;
using System.Threading.Tasks;
using TuCredito.DTOs;

namespace TuCredito.Services.Interfaces
{
    public interface ICheckoutService
    {
        Task<GeneratePaymentLinkResponseDTO> CreatePaymentPreference(GeneratePaymentLinkRequestDTO request, CancellationToken cancellationToken = default);
        Task<WebhookProcessResultDTO> ProcessWebhook(WebhookPaymentPayloadDTO payload, CancellationToken cancellationToken = default);
    }
}
