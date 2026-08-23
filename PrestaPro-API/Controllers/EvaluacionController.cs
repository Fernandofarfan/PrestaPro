using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestaPro.DTOs;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers;
    [Authorize]
    [Route("api/credit-evaluation")]
    [ApiController]
    public class EvaluacionController : ControllerBase
    {
        private readonly IEvaluacionCrediticiaService _evaluacionService;

        public EvaluacionController(IEvaluacionCrediticiaService evaluacionService)
        {
            _evaluacionService = evaluacionService;
        }

        [HttpPost]
        public async Task<ActionResult<EvaluacionCrediticiaResponseDTO>> Evaluar([FromBody] EvaluacionCrediticiaRequestDTO request, CancellationToken cancellationToken = default)
        {
            try
            {
                var resultado = await _evaluacionService.EvaluarRiesgoAsync(request, cancellationToken);
                return Ok(resultado);
            }
            catch
            {
                return StatusCode(500, new { mensaje = "Ocurrió un error al procesar la evaluación" });
            }
        }

        [HttpGet("scoring/{dni}")]
        public async Task<ActionResult<CreditScoringDTO>> ObtenerScoring(int dni, CancellationToken cancellationToken = default)
        {
            try
            {
                var scoring = await _evaluacionService.CalcularScoringAsync(dni, cancellationToken);
                return Ok(scoring);
            }
            catch (ArgumentException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { mensaje = "Error al calcular score crediticio: " + ex.Message });
            }
        }
    }
