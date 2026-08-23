using System.Threading;
using System.Threading.Tasks;
using PrestaPro.DTOs;

namespace PrestaPro.Services.Interfaces
{
    public interface ICheckoutService
    {
        Task<GeneratePaymentLinkResponseDTO> CreatePaymentPreference(GeneratePaymentLinkRequestDTO request, CancellationToken cancellationToken = default);
        Task<WebhookProcessResultDTO> ProcessWebhook(WebhookPaymentPayloadDTO payload, CancellationToken cancellationToken = default);
    }
}
