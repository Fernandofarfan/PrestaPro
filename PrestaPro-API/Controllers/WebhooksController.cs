using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestaPro.DTOs;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WebhooksController : ControllerBase
{
    private readonly IPagoOnlineService _pagoOnlineService;
    private readonly ICurrentUserService _currentUser;

    public WebhooksController(IPagoOnlineService pagoOnlineService, ICurrentUserService currentUser)
    {
        _pagoOnlineService = pagoOnlineService;
        _currentUser = currentUser;
    }

    [HttpPost("mercadopago")]
    [AllowAnonymous]
    public async Task<IActionResult> MercadoPagoWebhook([FromBody] MercadoPagoWebhookPayload payload)
    {
        var result = await _pagoOnlineService.ProcesarWebhookMercadoPagoAsync(payload);
        return Ok(result);
    }

    [Authorize]
    [HttpPost("generar-cobro")]
    public async Task<ActionResult<GenerarCobroOnlineResponseDto>> GenerarCobroOnline([FromBody] GenerarCobroOnlineRequestDto request)
    {
        try
        {
            var result = await _pagoOnlineService.GenerarCobroOnlineAsync(_currentUser.TenantId, request);
            return Ok(result);
        }
        catch (System.ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (System.UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPost("simular-pago")]
    public async Task<ActionResult<WebhookProcessResultDto>> SimularPago([FromBody] SimularPagoWebhookRequestDto request)
    {
        if (!_currentUser.IsAdmin && !_currentUser.IsSupervisor && !_currentUser.IsCajero)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Su rol no tiene permisos para registrar cobros online." });

        if (request.IdCuota <= 0 || request.Monto <= 0)
            return BadRequest(new { message = "Datos de simulación inválidos." });

        var result = await _pagoOnlineService.ProcesarPagoOnlineAsync(
            request.IdCuota,
            request.Monto,
            request.MedioPago,
            request.ExternalReference ?? $"SIM-{System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()}",
            _currentUser.TenantId);

        return result.Exitoso ? Ok(result) : BadRequest(new { message = result.Mensaje });
    }
}
