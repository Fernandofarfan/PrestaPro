using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestaPro.DTOs;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PortalController : ControllerBase
    {
        private readonly IPortalService _portalService;

        public PortalController(IPortalService portalService)
        {
            _portalService = portalService;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<PortalBorrowerInfoDTO>> Login([FromBody] PortalLoginRequestDTO request, CancellationToken cancellationToken)
        {
            if (request == null || request.Dni <= 0)
            {
                return BadRequest("Por favor ingrese un número de DNI válido.");
            }

            try
            {
                var summary = await _portalService.GetBorrowerAccountSummary(request.Dni, request.Telefono, cancellationToken);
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
        [AllowAnonymous]
        public async Task<ActionResult> RequestOtp([FromBody] PortalRequestOtpDTO request, CancellationToken cancellationToken)
        {
            try
            {
                var otp = await _portalService.RequestOtpAsync(request, cancellationToken);
                return Ok(new { message = "Código de verificación generado y enviado con éxito.", demoOtp = otp });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("verify-otp")]
        [AllowAnonymous]
        public async Task<ActionResult> VerifyOtp([FromBody] PortalVerifyOtpDTO request, CancellationToken cancellationToken)
        {
            try
            {
                var isValid = await _portalService.VerifyOtpAsync(request, cancellationToken);
                if (!isValid)
                    return BadRequest(new { message = "Código de seguridad incorrecto o vencido." });

                return Ok(new { message = "Código verificado correctamente.", valid = true });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("solicitar-renovacion")]
        [AllowAnonymous]
        public async Task<ActionResult<SolicitudRenovacionResponseDTO>> SolicitarRenovacion([FromBody] SolicitarRenovacionDTO request, CancellationToken cancellationToken)
        {
            try
            {
                var response = await _portalService.SolicitarRenovacionAsync(request, cancellationToken);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("verify-receipt/{idPago}")]
        [AllowAnonymous]
        public async Task<ActionResult<ReceiptVerificationDTO>> VerifyReceipt(int idPago, CancellationToken cancellationToken)
        {
            if (idPago <= 0)
            {
                return BadRequest("ID de pago inválido.");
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
