using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PrestaPro.Models.EntidadesApisTerceros;
using PrestaPro.Services.Interfaces.Clients;

namespace PrestaPro.Controllers;
    [Route("api/dollar")]
    [ApiController]
    public class DolarController : ControllerBase
    {
        private readonly IDolarService _service;

        public DolarController(IDolarService service)
        {
            _service = service;
        }

        [HttpGet("official/today")]
        public async Task<ActionResult<DolarOficialModel?>> GetDolarHoy(CancellationToken cancellationToken = default)
        {
            try
            {
                return await _service.GetDolarOficialAsync(cancellationToken);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener la cotización del dólar." });
            }
        }
    }
