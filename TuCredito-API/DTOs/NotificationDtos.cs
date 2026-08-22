using System;
using System.Collections.Generic;

namespace TuCredito.DTOs;

public class SendNotificationRequestDto
{
    public int Dni { get; set; }
    public int? IdPrestamo { get; set; }
    public int? IdCuota { get; set; }
    public string Canal { get; set; } = "WhatsApp"; // "WhatsApp", "Email", "SMS"
    public string TipoPlantilla { get; set; } = "VencimientoHoy"; // "Preventivo", "VencimientoHoy", "Mora1", "Mora7", "Mora15", "ReciboPago", "Personalizado"
    public string? MensajePersonalizado { get; set; }
}

public class NotificationItemDto
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public int Dni { get; set; }
    public string NombrePrestatario { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Canal { get; set; } = "WhatsApp";
    public string TipoPlantilla { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public string Estado { get; set; } = "Enviado"; // "Enviado", "Programado", "Fallido"
    public string? UrlAccion { get; set; }
}

public class NotificationSummaryDto
{
    public int RecordatoriosHoyPendientes { get; set; }
    public int AvisosMoraPendientes { get; set; }
    public int TotalNotificacionesEnviadasMes { get; set; }
    public List<NotificationItemDto> UltimasNotificaciones { get; set; } = new();
}

public class NotificationTemplatePreviewDto
{
    public string TipoPlantilla { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string ContenidoGenerado { get; set; } = string.Empty;
    public string UrlWhatsApp { get; set; } = string.Empty;
}
