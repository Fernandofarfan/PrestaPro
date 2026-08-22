using System;

namespace TuCredito.DTOs;

public class MercadoPagoWebhookPayload
{
    public string? Action { get; set; } // "payment.created", "payment.updated"
    public string? ApiVersion { get; set; }
    public MercadoPagoWebhookData? Data { get; set; }
    public DateTime? DateCreated { get; set; }
    public long? Id { get; set; }
    public bool LiveMode { get; set; }
    public string? Type { get; set; } // "payment"
    public int? UserId { get; set; }
}

public class MercadoPagoWebhookData
{
    public string? Id { get; set; }
}

public class GenerarCobroOnlineRequestDto
{
    public int IdCuota { get; set; }
    public decimal Monto { get; set; }
    public string? Concepto { get; set; }
    public string? MetodoPreferido { get; set; } = "QR"; // "QR", "Link", "Transferencia"
}

public class GenerarCobroOnlineResponseDto
{
    public string ExternalReference { get; set; } = string.Empty;
    public string PaymentLink { get; set; } = string.Empty;
    public string QrCodeContent { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public string Titular { get; set; } = string.Empty;
    public DateTime FechaExpiracion { get; set; }
}

public class SimularPagoWebhookRequestDto
{
    public int IdCuota { get; set; }
    public decimal Monto { get; set; }
    public string MedioPago { get; set; } = "MercadoPago"; // "MercadoPago", "Transferencia", "DebitoAutomatico"
    public string? ExternalReference { get; set; }
}

public class WebhookProcessResultDto
{
    public bool Exitoso { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public int? IdPago { get; set; }
    public int? IdCuota { get; set; }
    public decimal MontoCobrado { get; set; }
    public string EstadoCuotaResultante { get; set; } = string.Empty;
    public DateTime FechaProcesamiento { get; set; } = DateTime.UtcNow;
}
