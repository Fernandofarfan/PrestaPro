using PrestaPro.DTOs;

namespace PrestaPro.Controllers;
    public class SimulacionPrestamoOutputDTO
    {
        public decimal MontoCuota { get; set; }
        public decimal TotalAPagar { get; set; }

        public List<CuotaSimuladaDTO> DetalleCuotas { get; set; } = new();

        public decimal TasaEfectivaAnual { get; set; }

        public decimal? NuevoTotalAPagar { get; set; }
        public decimal? AhorroPorPagoAnticipado { get; set; }
    }
