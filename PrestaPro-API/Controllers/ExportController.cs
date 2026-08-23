#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ExportController : ControllerBase
    {
        private readonly IExportService _exportService;

        public ExportController(IExportService exportService)
        {
            _exportService = exportService;
        }

        [HttpGet("loans")]
        public async Task<IActionResult> ExportLoans(CancellationToken cancellationToken)
        {
            var fileBytes = await _exportService.ExportPrestamosCsvAsync(cancellationToken);
            var filename = $"Cartera_Prestamos_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv";
            return File(fileBytes, "text/csv; charset=utf-8", filename);
        }

        [HttpGet("cash")]
        public async Task<IActionResult> ExportCash([FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, CancellationToken cancellationToken)
        {
            var fileBytes = await _exportService.ExportCajaCsvAsync(desde, hasta, cancellationToken);
            var filename = $"Libro_Caja_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv";
            return File(fileBytes, "text/csv; charset=utf-8", filename);
        }

        [HttpGet("borrowers")]
        public async Task<IActionResult> ExportBorrowers(CancellationToken cancellationToken)
        {
            var fileBytes = await _exportService.ExportPrestatariosCsvAsync(cancellationToken);
            var filename = $"Padron_Clientes_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv";
            return File(fileBytes, "text/csv; charset=utf-8", filename);
        }

        [HttpGet("collections")]
        public async Task<IActionResult> ExportCollections([FromQuery] DateTime? fecha, CancellationToken cancellationToken)
        {
            var fileBytes = await _exportService.ExportRendicionCobradoresCsvAsync(fecha, cancellationToken);
            var filename = $"Rendicion_Cobranzas_{(fecha ?? DateTime.Today):yyyyMMdd}.csv";
            return File(fileBytes, "text/csv; charset=utf-8", filename);
        }

        [HttpGet("aging")]
        public async Task<IActionResult> ExportAging(CancellationToken cancellationToken)
        {
            var fileBytes = await _exportService.ExportCarteraAgingCsvAsync(cancellationToken);
            var filename = $"Aging_Morosidad_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv";
            return File(fileBytes, "text/csv; charset=utf-8", filename);
        }

        [HttpGet("account-statement/{dni}")]
        public async Task<IActionResult> ExportAccountStatement(int dni, CancellationToken cancellationToken)
        {
            try
            {
                var fileBytes = await _exportService.ExportarEstadoCuentaClienteAsync(dni, cancellationToken);
                var filename = $"Estado_Cuenta_DNI_{dni}_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv";
                return File(fileBytes, "text/csv; charset=utf-8", filename);
            }
            catch (ArgumentException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }
    }
}
