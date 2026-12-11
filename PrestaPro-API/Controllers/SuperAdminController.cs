#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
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
public class SuperAdminController : ControllerBase
{
    private readonly ISuperAdminService _superAdminService;
    private readonly ICurrentUserService _currentUser;

    public SuperAdminController(ISuperAdminService superAdminService, ICurrentUserService currentUser)
    {
        _superAdminService = superAdminService;
        _currentUser = currentUser;
    }

    private bool IsAuthorizedSuperAdmin()
    {
        return _currentUser.Rol.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase);
    }

    [HttpGet("stats")]
    public async Task<ActionResult<SuperAdminDashboardStatsDTO>> GetGlobalStats(CancellationToken cancellationToken)
    {
        if (!IsAuthorizedSuperAdmin())
            return Forbid();

        try
        {
            var stats = await _superAdminService.GetGlobalDashboardStatsAsync(cancellationToken);
            return Ok(stats);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpGet("tenants")]
    public async Task<ActionResult<List<TenantSummaryDTO>>> GetAllTenants(CancellationToken cancellationToken)
    {
        if (!IsAuthorizedSuperAdmin())
            return Forbid();

        try
        {
            var tenants = await _superAdminService.GetAllTenantsAsync(cancellationToken);
            return Ok(tenants);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPut("tenants/plan")]
    public async Task<IActionResult> UpdatePlan([FromBody] UpdateTenantPlanRequestDTO dto, CancellationToken cancellationToken)
    {
        if (!IsAuthorizedSuperAdmin())
            return Forbid();

        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var ok = await _superAdminService.UpdateTenantPlanAsync(dto, cancellationToken);
            return Ok(new { success = ok, message = "Plan y suscripción del inquilino actualizados." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPut("tenants/{id:int}/toggle-status")]
    public async Task<IActionResult> ToggleTenantStatus(int id, CancellationToken cancellationToken)
    {
        if (!IsAuthorizedSuperAdmin())
            return Forbid();

        try
        {
            var ok = await _superAdminService.ToggleTenantStatusAsync(id, cancellationToken);
            return Ok(new { success = ok, message = "Estado del inquilino actualizado." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPut("tenants/{id:int}/branding")]
    public async Task<IActionResult> UpdateBranding(int id, [FromBody] UpdateTenantBrandingDTO dto, CancellationToken cancellationToken)
    {
        if (!IsAuthorizedSuperAdmin() && (id != _currentUser.TenantId || !_currentUser.IsAdmin))
            return Forbid();

        try
        {
            var ok = await _superAdminService.UpdateBrandingAsync(id, dto, cancellationToken);
            return Ok(new { success = ok, message = "Marca blanca y logotipos guardados correctamente." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }
}
