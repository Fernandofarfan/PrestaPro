using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PrestaPro.Core;
using PrestaPro.DTOs;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CheckoutController : ControllerBase
    {
        private static readonly JsonSerializerOptions WebhookJsonOptions = new(JsonSerializerDefaults.Web);

        private readonly ICheckoutService _checkoutService;
        private readonly PlatformSettings _settings;

        public CheckoutController(ICheckoutService checkoutService, PlatformSettings settings)
        {
            _checkoutService = checkoutService;
            _settings = settings;
        }

        [HttpPost("preference")]
        [AllowAnonymous]
        [EnableRateLimiting("public")]
        public async Task<ActionResult<GeneratePaymentLinkResponseDTO>> CreatePreference([FromBody] GeneratePaymentLinkRequestDTO request, CancellationToken cancellationToken)
        {
            if (request == null || request.IdCuota <= 0)
            {
                return BadRequest(new { message = "Datos de solicitud inválidos." });
            }

            try
            {
                var result = await _checkoutService.CreatePaymentPreference(request, cancellationToken);
                return Ok(result);
            }
            catch (System.ArgumentException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Notificación servidor a servidor de la pasarela de pagos. Requiere la cabecera
        /// X-Signature: sha256=HMAC_SHA256(PAYMENTS_WEBHOOK_SECRET, cuerpo_crudo).
        /// </summary>
        [HttpPost("webhook")]
        [AllowAnonymous]
        public async Task<ActionResult<WebhookProcessResultDTO>> ProcessWebhook(CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(_settings.PaymentsWebhookSecret))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "El webhook de pagos no está habilitado. Configure PAYMENTS_WEBHOOK_SECRET." });
            }

            using var reader = new StreamReader(Request.Body, Encoding.UTF8);
            var rawBody = await reader.ReadToEndAsync(cancellationToken);

            if (!WebhookSignature.IsValid(rawBody, Request.Headers[WebhookSignature.HeaderName].ToString(), _settings.PaymentsWebhookSecret))
            {
                return Unauthorized(new { message = "Firma del webhook inválida." });
            }

            WebhookPaymentPayloadDTO? payload;
            try
            {
                payload = JsonSerializer.Deserialize<WebhookPaymentPayloadDTO>(rawBody, WebhookJsonOptions);
            }
            catch (JsonException)
            {
                return BadRequest(new { message = "El cuerpo del webhook no es un JSON válido." });
            }

            if (payload == null)
            {
                return BadRequest(new { message = "Payload vacío." });
            }

            var result = await _checkoutService.ProcessWebhook(payload, cancellationToken);
            return Ok(result);
        }
    }
}
