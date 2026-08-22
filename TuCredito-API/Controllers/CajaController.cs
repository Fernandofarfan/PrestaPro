using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TuCredito.DTOs;
using TuCredito.Services.Interfaces;

namespace TuCredito.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CajaController : ControllerBase
{
    private readonly ICajaService _cajaService;

    public CajaController(ICajaService cajaService)
    {
        _cajaService = cajaService;
    }

    [HttpGet("resumen")]
    public async Task<ActionResult<ResumenCajaDTO>> GetResumen([FromQuery] DateTime? fecha, CancellationToken cancellationToken)
    {
        var resumen = await _cajaService.GetResumenCajaAsync(fecha, cancellationToken);
        return Ok(resumen);
    }

    [HttpGet("movimientos")]
    public async Task<ActionResult<List<CajaMovimientoDTO>>> GetMovimientos(
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta,
        [FromQuery] string? tipo,
        CancellationToken cancellationToken)
    {
        var movimientos = await _cajaService.GetMovimientosAsync(desde, hasta, tipo, cancellationToken);
        return Ok(movimientos);
    }

    [HttpPost("movimientos")]
    public async Task<ActionResult<CajaMovimientoDTO>> RegistrarMovimiento([FromBody] NuevoMovimientoCajaDTO dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var nuevo = await _cajaService.RegistrarMovimientoManualAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetResumen), new { id = nuevo.IdMovimiento }, nuevo);
    }

    [HttpPost("transferencia")]
    public async Task<IActionResult> RegistrarTransferencia([FromBody] TransferenciaCajasDTO dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var ok = await _cajaService.RegistrarTransferenciaAsync(dto, cancellationToken);
            if (ok) return Ok(new { message = "Transferencia interna registrada correctamente." });
            return BadRequest(new { message = "No se pudo registrar la transferencia." });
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

    [HttpDelete("movimientos/{id:int}")]
    public async Task<IActionResult> EliminarMovimiento(int id, CancellationToken cancellationToken)
    {
        await _cajaService.EliminarMovimientoManualAsync(id, cancellationToken);
        return NoContent();
    }
}
