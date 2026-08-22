using System;

namespace TuCredito.DTOs
{
    public class GeneratePaymentLinkRequestDTO
    {
        public int IdCuota { get; set; }
        public int IdPrestamo { get; set; }
        public decimal Monto { get; set; }
        public string? Moneda { get; set; } = "ARS";
    }

    public class GeneratePaymentLinkResponseDTO
    {
        public string PreferenceId { get; set; } = string.Empty;
        public string CheckoutUrl { get; set; } = string.Empty;
        public string QrData { get; set; } = string.Empty;
        public string ExternalReference { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public string Moneda { get; set; } = "ARS";
    }

    public class WebhookPaymentPayloadDTO
    {
        public string? Id { get; set; }
        public string? Type { get; set; }
        public string? Action { get; set; }
        public string? ExternalReference { get; set; }
        public decimal? Amount { get; set; }
        public string? Status { get; set; }
    }

    public class WebhookProcessResultDTO
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? IdPago { get; set; }
        public int? IdCuota { get; set; }
    }
}
