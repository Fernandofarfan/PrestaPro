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
            catch (System.ArgumentException ex)
            {
                return NotFound(new { message = ex.Message });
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
