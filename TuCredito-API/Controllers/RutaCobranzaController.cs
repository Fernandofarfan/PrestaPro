using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using TuCredito.DTOs;
using TuCredito.Services.Interfaces;

namespace TuCredito.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RutaCobranzaController : ControllerBase
    {
        private readonly IRutaCobranzaService _rutaService;

        public RutaCobranzaController(IRutaCobranzaService rutaService)
        {
            _rutaService = rutaService;
        }

        [HttpGet]
        public async Task<ActionResult<List<RutaCobroItemDTO>>> GetHojaDeRuta([FromQuery] DateTime? fecha, [FromQuery] int? frecuencia, CancellationToken cancellationToken)
        {
            var items = await _rutaService.GetHojaDeRuta(fecha, frecuencia, cancellationToken);
            return Ok(items);
        }

        [HttpPost("cobro-express")]
        public async Task<ActionResult<CobroExpressResponseDTO>> RegistrarCobroExpress([FromBody] CobroExpressRequestDTO request, CancellationToken cancellationToken)
        {
            var response = await _rutaService.RegistrarCobroExpress(request, cancellationToken);
            return Ok(response);
        }
    }
}
