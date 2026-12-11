using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PrestaPro.Core;
using PrestaPro.DTOs;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [AllowAnonymous]
    [EnableRateLimiting("public")]
    public class PortalController : ControllerBase
    {
        private readonly IPortalService _portalService;
        private readonly PlatformSettings _settings;

        public PortalController(IPortalService portalService, PlatformSettings settings)
        {
            _portalService = portalService;
            _settings = settings;
        }

        [HttpPost("login")]
        public async Task<ActionResult<PortalBorrowerInfoDTO>> Login([FromBody] PortalLoginRequestDTO request, CancellationToken cancellationToken)
        {
            if (request == null || request.Dni <= 0)
            {
                return BadRequest(new { message = "Por favor ingrese un número de DNI válido." });
            }

            try
            {
                var summary = await _portalService.LoginAsync(request, cancellationToken);
                return Ok(summary);
            }
            catch (ArgumentException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
        }

        [HttpPost("request-otp")]
        public async Task<ActionResult> RequestOtp([FromBody] PortalRequestOtpDTO request, CancellationToken cancellationToken)
        {
            try
            {
                var codigoDemo = await _portalService.RequestOtpAsync(request, _settings.DemoMode, cancellationToken);
                return Ok(new
                {
                    message = "Código de verificación generado y enviado con éxito.",
                    demoOtp = codigoDemo
                });
            }
            catch (Exception ex) when (ex is ArgumentException or UnauthorizedAccessException)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("verify-otp")]
        public async Task<ActionResult> VerifyOtp([FromBody] PortalVerifyOtpDTO request, CancellationToken cancellationToken)
        {
            var isValid = await _portalService.VerifyOtpAsync(request, cancellationToken);
            if (!isValid)
                return BadRequest(new { message = "Código de seguridad incorrecto o vencido." });

            return Ok(new { message = "Código verificado correctamente.", valid = true });
        }

        [HttpPost("solicitar-renovacion")]
        public async Task<ActionResult<SolicitudRenovacionResponseDTO>> SolicitarRenovacion([FromBody] SolicitarRenovacionDTO request, CancellationToken cancellationToken)
        {
            try
            {
                var response = await _portalService.SolicitarRenovacionAsync(request, cancellationToken);
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
        }

        [HttpGet("verify-receipt/{idPago}")]
        public async Task<ActionResult<ReceiptVerificationDTO>> VerifyReceipt(int idPago, CancellationToken cancellationToken)
        {
            if (idPago <= 0)
            {
                return BadRequest(new { message = "ID de pago inválido." });
            }

            var verification = await _portalService.GetReceiptVerification(idPago, cancellationToken);
            if (!verification.Valido)
            {
                return NotFound(new { message = "Comprobante no encontrado o inválido." });
            }

            return Ok(verification);
        }
    }
}
