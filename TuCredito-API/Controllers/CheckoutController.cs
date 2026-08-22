using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TuCredito.DTOs;
using TuCredito.Services.Interfaces;

namespace TuCredito.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CheckoutController : ControllerBase
    {
        private readonly ICheckoutService _checkoutService;

        public CheckoutController(ICheckoutService checkoutService)
        {
            _checkoutService = checkoutService;
        }

        [HttpPost("preference")]
        [AllowAnonymous]
        public async Task<ActionResult<GeneratePaymentLinkResponseDTO>> CreatePreference([FromBody] GeneratePaymentLinkRequestDTO request, CancellationToken cancellationToken)
        {
            if (request == null || request.IdCuota <= 0)
            {
                return BadRequest("Datos de solicitud inválidos.");
            }

            var result = await _checkoutService.CreatePaymentPreference(request, cancellationToken);
            return Ok(result);
        }

        [HttpPost("webhook")]
        [AllowAnonymous]
        public async Task<ActionResult<WebhookProcessResultDTO>> ProcessWebhook([FromBody] WebhookPaymentPayloadDTO payload, CancellationToken cancellationToken)
        {
            var result = await _checkoutService.ProcessWebhook(payload, cancellationToken);
            return Ok(result);
        }
    }
}
