using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TuCredito.Services.Interfaces;
using TuCredito.DTOs;
using TuCredito.DTOs.Dashboard;

namespace TuCredito.Controllers;
    [Authorize]
    [Route("api/dashboard")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("kpis")]
        public async Task<ActionResult<DashboardKpisDTO>> GetKpis([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
        {
            try
            {
                var kpis = await _dashboardService.GetKpisAsync(from, to, cancellationToken);
                return Ok(kpis);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener KPIs." });
            }
        }

        [HttpGet("cash-flow-projection")]
        public async Task<ActionResult<List<GraficoDatoDTO>>> GetProyeccionFlujoCaja(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetProyeccionFlujoCajaAsync(cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener proyección de flujo de caja." });
            }
        }

        [HttpGet("loans-trend")]
        public async Task<ActionResult<List<SerieTiempoDTO>>> GetEvolucionColocacion([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetEvolucionColocacionAsync(from, to, cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener evolución de colocación." });
            }
        }

        [HttpGet("risk-composition")]
        public async Task<ActionResult<List<GraficoDatoDTO>>> GetComposicionRiesgo(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetComposicionRiesgoAsync(cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener composición de riesgo." });
            }
        }

        [HttpGet("loans-by-status")]
        public async Task<ActionResult<List<GraficoDatoDTO>>> GetPrestamosPorEstado(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetPrestamosPorEstadoAsync(cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener préstamos por estado." });
            }
        }

        [HttpGet("monthly-collections")]
        public async Task<ActionResult<List<SerieTiempoDTO>>> GetFlujoCobranzas([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetFlujoCobranzasAsync(from, to, cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener flujo de cobranzas." });
            }
        }

        [HttpGet("delinquency")]
        public async Task<ActionResult<List<MorosidadDetalleDTO>>> GetMorosidadDetallada(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetMorosidadDetalladaAsync(cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener detalle de morosidad." });
            }
        }

        [HttpGet("upcoming-installments")]
        public async Task<ActionResult<List<CuotaVencerDTO>>> GetCuotasAVencer(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetCuotasAVencerAsync(cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener cuotas a vencer." });
            }
        }

        [HttpGet("recent-transactions")]
        public async Task<ActionResult<List<TransactionDTO>>> GetRecentTransactions(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetRecentTransactionsAsync(cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener transacciones recientes." });
            }
        }

        [HttpGet("customer-ranking")]
        public async Task<ActionResult<List<GraficoDatoDTO>>> GetRankingClientes(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetRankingClientesDeudaAsync(cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener ranking de clientes." });
            }
        }

        [HttpGet("rate-analysis")]
        public async Task<ActionResult<AnalistaTasaDTO>> GetAnalisisTasas(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetAnalisisTasasAsync(cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener análisis de tasas." });
            }
        }


        [HttpGet("balance-evolution")]
        public async Task<ActionResult<List<SerieTiempoDTO>>> GetEvolucionSaldo(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetEvolucionSaldoAsync(cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener evolución de saldo." });
            }
        }

        [HttpGet("aging-mora")]
        public async Task<ActionResult<AgingMoraDTO>> GetAgingMora(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _dashboardService.GetAgingMoraAsync(cancellationToken);
                return Ok(result);
            }
            catch
            {
                return StatusCode(500, new { message = "Error al obtener análisis de antigüedad de deuda." });
            }
        }
    }
