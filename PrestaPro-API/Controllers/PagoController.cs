using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AutoMapper;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers;

[Authorize]
[Route("api/payments")]
[ApiController]
public class PagoController : ControllerBase
{
    private readonly IPagoService _service;
    private readonly IMapper _mapper;

    public PagoController(IPagoService service, IMapper mapper)
    {
        _service = service;
        _mapper = mapper;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        try
        {
            var pagos = await _service.GetAllPagos(cancellationToken);
            var dtos = _mapper.Map<List<PagoOutputDTO>>(pagos);
            return Ok(dtos);
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error al obtener los pagos." });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        try
        {
            var pago = await _service.GetPagoById(id, cancellationToken);
            if (pago == null) return NotFound(new { message = "El pago indicado no existe" });
            return Ok(pago);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error al obtener el pago." });
        }
    }

    [HttpGet("filter")]
    public async Task<IActionResult> GetConFiltro([FromQuery] string? nombre, [FromQuery] int? mes, CancellationToken cancellationToken)
    {
        try
        {
            var pagos = await _service.GetPagoConFiltro(nombre, mes, cancellationToken);
            if (pagos == null) return Ok(new List<PagoOutputDTO>());
            
            return Ok(pagos);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error al filtrar pagos." });
        }
    }

    [HttpGet("paged")]
    public async Task<ActionResult<PagedResult<PagoOutputDTO>>> GetPaginado(
        [FromQuery] string? nombre,
        [FromQuery] int? mes,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var pagos = await _service.GetPagosPaginadosConFiltro(nombre, mes, pageNumber, pageSize, cancellationToken);
            return Ok(pagos);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error al obtener pagos paginados." });
        }
    }

    [HttpPost]
    public async Task<IActionResult> RegistrarPago([FromBody] PagoInputDTO nvoPago, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var pago = _mapper.Map<Pago>(nvoPago);
            await _service.NewPago(pago, cancellationToken);
            return Ok(new { message = "Pago registrado correctamente", idPago = pago.IdPago });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error al registrar el pago." });
        }
    }

    [HttpPost("advance")]
    public async Task<IActionResult> RegistrarPagoAnticipado([FromBody] PagoInputDTO nvoPago, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var pago = _mapper.Map<Pago>(nvoPago);
            await _service.RegistrarPagoAnticipadoAsync(pago, cancellationToken);
            return Ok(new { message = "Pago anticipado registrado correctamente", idPago = pago.IdPago });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error al registrar el pago anticipado." });
        }
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateEstado(int id, [FromBody] string estado, CancellationToken cancellationToken) 
    {
        if (string.IsNullOrWhiteSpace(estado)) 
            return BadRequest(new { message = "El estado es obligatorio" });

        var estadosPermitidos = new[] { "Pendiente", "Pagado", "Vencido", "Cancelado", "Rechazado", "Anulado" };
        if (!estadosPermitidos.Contains(estado, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = $"Estado no válido. Valores permitidos: {string.Join(", ", estadosPermitidos)}" });

        try
        {
            await _service.UpdatePago(id, estado, cancellationToken);
            return Ok(new { message = "Estado del pago actualizado" });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error al actualizar el estado del pago." });
        }
    }

    [HttpPost("{id:int}/anular")]
    public async Task<IActionResult> AnularPago(int id, [FromBody] string? motivo, CancellationToken cancellationToken)
    {
        try
        {
            var razon = string.IsNullOrWhiteSpace(motivo) ? "Anulación solicitada por el usuario" : motivo;
            await _service.AnularPagoAsync(id, razon, cancellationToken);
            return Ok(new { message = "Pago anulado correctamente. Saldos y caja recalculados." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error al anular el pago." });
        }
    }

    [HttpPost("cascada")]
    public async Task<ActionResult<PagoCascadaResponseDTO>> RegistrarPagoCascada([FromBody] PagoCascadaRequestDTO dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var resultado = await _service.RegistrarPagoCascadaAsync(dto, cancellationToken);
            return Ok(resultado);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }
}
