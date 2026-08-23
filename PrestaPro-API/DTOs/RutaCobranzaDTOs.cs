using System;
using System.Collections.Generic;

namespace PrestaPro.DTOs
{
    public class RutaCobroItemDTO
    {
        public int IdCuota { get; set; }
        public int IdPrestamo { get; set; }
        public int NroCuota { get; set; }
        public int TotalCuotas { get; set; }
        public decimal MontoCuota { get; set; }
        public decimal SaldoPendiente { get; set; }
        public DateTime FecVto { get; set; }
        public int IdEstadoCuota { get; set; }
        public int DniPrestatario { get; set; }
        public string NombrePrestatario { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Domicilio { get; set; }
        public int FrecuenciaPago { get; set; } // 1: Mensual, 2: Quincenal, 3: Semanal, 4: Diario
        public string Moneda { get; set; } = "ARS";
        public bool EstaVencida { get; set; }
    }

    public class CobroExpressRequestDTO
    {
        public int IdCuota { get; set; }
        public decimal Monto { get; set; }
        public int IdMedioPago { get; set; } = 1; // 1: Efectivo
        public string? Observaciones { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
    }

    public class CobroExpressResponseDTO
    {
        public bool Success { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public int IdPago { get; set; }
        public int IdCuota { get; set; }
        public decimal MontoPagado { get; set; }
        public decimal SaldoRestante { get; set; }
        public string? HashComprobante { get; set; }
    }

    public class RegistrarVisitaFallidaDTO
    {
        public int IdCuota { get; set; }
        public string Motivo { get; set; } = "No se encontraba en el domicilio";
        public DateTime? FechaPromesaPago { get; set; }
        public string? Observaciones { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
    }
}

