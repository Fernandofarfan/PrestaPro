using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers;
    [ApiController]
    [Route("api/calculator")]
    public class CalculadoraController : ControllerBase
    {
        private readonly ICalculadoraService _calculadoraService;

        public CalculadoraController(ICalculadoraService calculadoraService)
        {
            _calculadoraService = calculadoraService;
        }


        [HttpPost("simulate")]
        [AllowAnonymous]
        [EnableRateLimiting("simulator")]
        public ActionResult<SimulacionPrestamoOutputDTO> SimularPrestamo(
            [FromBody] SimulacionPrestamoEntryDTO entry)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var resultado = _calculadoraService.CalcularSimulacion(entry);
                return Ok(resultado);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error al simular el préstamo." });
            }
        }
    }