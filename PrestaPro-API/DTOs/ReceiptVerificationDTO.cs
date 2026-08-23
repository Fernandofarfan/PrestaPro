using System;

namespace PrestaPro.DTOs
{
    public class ReceiptVerificationDTO
    {
        public bool Valido { get; set; } = true;
        public int IdPago { get; set; }
        public string NumeroComprobante { get; set; } = string.Empty;
        public DateTime FechaPago { get; set; }
        public decimal Monto { get; set; }
        public string Moneda { get; set; } = "ARS";
        public string Estado { get; set; } = string.Empty;
        public string MedioPago { get; set; } = string.Empty;
        public int IdPrestamo { get; set; }
        public int NroCuota { get; set; }
        public int? TotalCuotas { get; set; }
        public string PrestatarioNombre { get; set; } = string.Empty;
        public string PrestatarioDni { get; set; } = string.Empty;
        public string PrestamistaNombre { get; set; } = string.Empty;
        public string PrestamistaCuit { get; set; } = string.Empty;
        public string PrestamistaDireccion { get; set; } = string.Empty;
        public decimal SaldoRestante { get; set; }
        public DateTime FechaVerificacion { get; set; } = DateTime.UtcNow;
    }
}
