#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestaPro.DTOs;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers;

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

        try
        {
            var nuevo = await _cajaService.RegistrarMovimientoManualAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetResumen), new { id = nuevo.IdMovimiento }, nuevo);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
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
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost("cierre")]
    public async Task<ActionResult<CierreCajaResponseDTO>> EjecutarCierreCaja([FromBody] CierreCajaRequestDTO dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var cierre = await _cajaService.EjecutarCierreCajaAsync(dto, cancellationToken);
            return Ok(cierre);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpGet("cierres")]
    public async Task<ActionResult<List<CierreCajaResponseDTO>>> GetHistorialCierres(CancellationToken cancellationToken)
    {
        try
        {
            var cierres = await _cajaService.GetHistorialCierresAsync(cancellationToken);
            return Ok(cierres);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpDelete("movimientos/{id:int}")]
    public async Task<IActionResult> EliminarMovimiento(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _cajaService.EliminarMovimientoManualAsync(id, cancellationToken);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("rendicion-cobradores")]
    public async Task<ActionResult<RendicionCobradorResumenDTO>> GetRendicionCobradores([FromQuery] DateTime? fecha, CancellationToken cancellationToken)
    {
        try
        {
            var rendicion = await _cajaService.GetRendicionCobradoresAsync(fecha, cancellationToken);
            return Ok(rendicion);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost("boveda/recepcion")]
    public async Task<ActionResult<EntregaBovedaDTO>> RecepcionarBoveda([FromBody] RecepcionBovedaRequestDTO dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        try
        {
            var entrega = await _cajaService.RecibirRendicionCobradorAsync(dto, cancellationToken);
            return Ok(entrega);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpGet("boveda/entregas")]
    public async Task<ActionResult<List<EntregaBovedaDTO>>> GetEntregasBoveda([FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, CancellationToken cancellationToken)
    {
        try
        {
            var entregas = await _cajaService.GetEntregasBovedaAsync(desde, hasta, cancellationToken);
            return Ok(entregas);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }
}

