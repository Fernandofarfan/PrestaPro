using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestaPro.DTOs;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationDispatcherService _notificationService;
    private readonly ICurrentUserService _currentUser;

    public NotificationsController(INotificationDispatcherService notificationService, ICurrentUserService currentUser)
    {
        _notificationService = notificationService;
        _currentUser = currentUser;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<NotificationSummaryDto>> GetSummary()
    {
        var result = await _notificationService.GetNotificationSummaryAsync(_currentUser.TenantId);
        return Ok(result);
    }

    [HttpGet("preview")]
    public async Task<ActionResult<NotificationTemplatePreviewDto>> GetPreview(
        [FromQuery] int dni,
        [FromQuery] string tipoPlantilla = "VencimientoHoy",
        [FromQuery] int? idCuota = null)
    {
        try
        {
            var preview = await _notificationService.GetTemplatePreviewAsync(_currentUser.TenantId, dni, tipoPlantilla, idCuota);
            return Ok(preview);
        }
        catch (System.ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost("send")]
    public async Task<ActionResult<NotificationItemDto>> SendNotification([FromBody] SendNotificationRequestDto request)
    {
        if (request.Dni <= 0)
            return BadRequest(new { message = "DNI inválido" });

        var item = await _notificationService.SendNotificationAsync(_currentUser.TenantId, request);
        return Ok(item);
    }

    [HttpPost("dispatch-automatic")]
    public async Task<IActionResult> DispatchAutomatic()
    {
        var count = await _notificationService.DispatchAutomaticRemindersAsync(_currentUser.TenantId);
        return Ok(new { message = $"Se procesaron y programaron {count} recordatorios automáticos del día." });
    }
}
