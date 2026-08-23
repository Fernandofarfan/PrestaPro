namespace PrestaPro.DTOs;
    public class PagoOutputDTO
    {
        public int IdPago { get; set; }
        public int NroCuota { get; set; }
        public int CantidadTotalCuotas { get; set; }
        public decimal Monto { get; set; }
        public DateTime FecPago { get; set; }
        public int MedioPago { get; set; }
        public string Estado { get; set; } = "Aprobado";
        public decimal MontoMora { get; set; }
        public decimal MontoInteres { get; set; }
        public decimal MontoCapital { get; set; }
        public decimal SaldoAFavorGenerado { get; set; }
        public string? Observaciones { get; set; }
        public string NombreCliente { get; set; } = string.Empty;
        public string ApellidoCliente { get; set; } = string.Empty;
        public int DniCliente { get; set; }
    }
