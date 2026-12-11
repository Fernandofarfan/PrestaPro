using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrestaPro.Models;
using PrestaPro.Security;

namespace PrestaPro.Controllers;

[Authorize]
[Route("api/audit")]
[ApiController]
public class AuditController : ControllerBase
{
    private readonly PrestaProContext _context;
    private readonly ICurrentUserService _currentUser;

    public AuditController(PrestaProContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> ObtenerLogs(
        [FromQuery] int? page = 1,
        [FromQuery] int? pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var pagina = Math.Max(page ?? 1, 1);
        var tamano = Math.Clamp(pageSize ?? 50, 1, 200);

        if (!_currentUser.IsAdmin && !_currentUser.IsSupervisor)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Sólo administradores y supervisores pueden consultar la auditoría." });

        var tenantId = _currentUser.TenantId;
        var usuariosEmpresa = await _context.Prestamistas
            .Where(p => p.Id == tenantId || p.EmpresaId == tenantId)
            .Select(p => p.Id.ToString())
            .ToListAsync(cancellationToken);

        var query = _context.AuditLogs
            .Where(a => usuariosEmpresa.Contains(a.UserId))
            .OrderByDescending(a => a.Timestamp)
            .AsQueryable();

        var total = await query.CountAsync(cancellationToken);

        var logs = await query
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(a => new AuditLogDTO
            {
                Id = a.Id,
                EntityName = a.EntityName,
                Action = a.Action,
                Timestamp = a.Timestamp,
                UserId = a.UserId,
                EntityId = a.EntityId,
                Changes = a.Changes
            })
            .ToListAsync(cancellationToken);

        return Ok(new { total, pagina, tamano, items = logs });
    }
}

public class AuditLogDTO
{
    public int Id { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? Changes { get; set; }
}
