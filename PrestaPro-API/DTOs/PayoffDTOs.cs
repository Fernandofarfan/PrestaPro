using System.ComponentModel.DataAnnotations;

namespace PrestaPro.DTOs
{
    public class PayoffPreviewDTO
    {
        public int IdPrestamo { get; set; }
        public int DniPrestatario { get; set; }
        public string NombrePrestatario { get; set; } = string.Empty;
        public string Moneda { get; set; } = "ARS";
        
        public int CuotasTotales { get; set; }
        public int CuotasPagadas { get; set; }
        public int CuotasPendientes { get; set; }

        public decimal SaldoTotalSinDescuento { get; set; }
        public decimal CapitalPendienteNeto { get; set; }
        public decimal InteresesFuturosBonificados { get; set; }
        public decimal MoraAcumulada { get; set; }
        public decimal TotalLiquidacion { get; set; }
        public decimal AhorroTotal { get; set; }
        
        public DateTime FechaCalculo { get; set; } = DateTime.UtcNow;
    }

    public class PayoffRequestDTO
    {
        [Required(ErrorMessage = "El ID del préstamo es obligatorio.")]
        public int IdPrestamo { get; set; }

        [Required(ErrorMessage = "El monto de liquidación es obligatorio.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor a 0.")]
        public decimal MontoLiquidacion { get; set; }

        public int IdMedioPago { get; set; } = 1; // 1 = Efectivo

        public decimal DescuentoQuitaMora { get; set; } = 0;

        public string? Observaciones { get; set; }
    }
}
