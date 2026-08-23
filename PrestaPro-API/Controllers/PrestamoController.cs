using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using PrestaPro.DTOs;


using PrestaPro.Models;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers;
    [Authorize] 
    [Route("api/loans")]
    [ApiController]
    public class PrestamoController : ControllerBase
    {
        private readonly IPrestamoService _service;
        public PrestamoController(IPrestamoService service)
        {
            _service = service;
        }
        [HttpGet]
        public async Task<ActionResult<List<PrestamoDTO>>> ObtenerTodos(CancellationToken cancellationToken)
        {
            try
            {
                var lista = await _service.GetAll(cancellationToken);
                return Ok(lista);
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error al obtener los préstamos." });
            }

        }

        [HttpGet("{id}")]
        public async Task<ActionResult<PrestamoDTO>> ObtenerPorId(int id, CancellationToken cancellationToken)
        {
            try
            {
                var prestamo = await _service.GetPrestamoById(id, cancellationToken);
                if (prestamo == null)
                    return NotFound(new { message = "Préstamo no encontrado." });
                return Ok(prestamo);
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error al obtener el préstamo." });
            }
        }

        [HttpGet("borrower/{dni:int}")]
        public async Task<ActionResult<List<PrestamoDTO>>> ObtenerPorDniPrestatario(int dni, CancellationToken cancellationToken)
        {
            try
            {
                var lista = await _service.GetPrestamosByDni(dni, cancellationToken);
                return Ok(lista);
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error al obtener los préstamos del prestatario." });
            }
        }

        [HttpGet("filter")] 
        public async Task<ActionResult<List<PrestamoDTO>>> ObtenerConFiltro(string? nombre, int? estado, int? mesVto, int? anio, CancellationToken cancellationToken)
        {
            try
            {
                var lista = await _service.GetPrestamoConFiltro(nombre, estado, mesVto, anio, cancellationToken);
                return Ok(lista);
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error al filtrar préstamos." });
            }
        }

        [HttpGet("paged")]
        public async Task<ActionResult<PagedResult<PrestamoDTO>>> ObtenerPaginado(
            [FromQuery] string? nombre,
            [FromQuery] int? estado,
            [FromQuery] int? mesVto,
            [FromQuery] int? anio,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var resultado = await _service.GetPrestamoPaginadoConFiltro(nombre, estado, mesVto, anio, pageNumber, pageSize, cancellationToken);
                return Ok(resultado);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error al obtener préstamos paginados." });
            }
        }

        [HttpGet("{id}/summary")]
        public async Task<ActionResult<ResumenPrestamoDTO>> ObtenerResumen(int id, CancellationToken cancellationToken)
        {
            try
            {
                var resumen = await _service.GetResumenPrestamo(id, cancellationToken);
                if (resumen == null)
                    return NotFound(new { message = "Resumen no encontrado." });
                return Ok(resumen);
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error al obtener el resumen del préstamo." });
            }
        }

        [HttpPost]
        public async Task<ActionResult> Crear([FromBody] PrestamoDTO prestamo, CancellationToken cancellationToken)
        {
            try
            {
                var resultado = await _service.PostPrestamo(prestamo, cancellationToken);
                if (resultado == null) return BadRequest(new { message = "No se pudo registrar el préstamo. Verifique los datos ingresados." });
                
                return StatusCode(201, new { idPrestamo = resultado.IdPrestamo, message = "Préstamo registrado correctamente." });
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

        [HttpPut("{id}/archive")]
        public async Task<IActionResult> Archivar(int id, CancellationToken cancellationToken)
        {
            try
            {
                var resultado = await _service.SoftDelete(id, cancellationToken);
                if (resultado) return Ok(new { message = "Préstamo finalizado correctamente." });
                return BadRequest(new { message = "No se pudo finalizar el préstamo." });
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

        [HttpDelete("{id}")]
        public async Task<IActionResult> Eliminar(int id, CancellationToken cancellationToken)
        {
            try
            {
                var resultado = await _service.Delete(id, cancellationToken);
                if (resultado) return Ok(new { message = "Préstamo eliminado correctamente." });
                return BadRequest(new { message = "No se pudo eliminar el préstamo." });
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

        [HttpGet("{id}/refinanciar-preview")]
        public async Task<ActionResult<RefinanciacionPreviewDTO>> ObtenerPreviewRefinanciacion(int id, CancellationToken cancellationToken)
        {
            try
            {
                var preview = await _service.GetRefinanciacionPreview(id, cancellationToken);
                return Ok(preview);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost("refinanciar")]
        public async Task<ActionResult<PrestamoDTO>> Refinanciar([FromBody] RefinanciarPrestamoRequestDTO dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var nuevoPrestamo = await _service.RefinanciarPrestamo(dto, cancellationToken);
                return Ok(nuevoPrestamo);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("{id}/payoff-preview")]
        public async Task<ActionResult<PayoffPreviewDTO>> ObtenerPreviewPayoff(int id, CancellationToken cancellationToken)
        {
            try
            {
                var preview = await _service.GetPayoffPreview(id, cancellationToken);
                return Ok(preview);
            }
            catch (ArgumentException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost("{id}/payoff")]
        public async Task<IActionResult> CancelarAnticipadamente(int id, [FromBody] PayoffRequestDTO dto, CancellationToken cancellationToken)
        {
            if (dto.IdPrestamo <= 0) dto.IdPrestamo = id;
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var ok = await _service.EjecutarPayoff(id, dto, cancellationToken);
                if (ok) return Ok(new { message = "Liquidación y cancelación anticipada realizada con éxito." });
                return BadRequest(new { message = "No se pudo realizar la liquidación." });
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
    }
