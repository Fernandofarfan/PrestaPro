#nullable enable
using System;

namespace PrestaPro.Models;

public partial class NotificacionLog
{
    public int Id { get; set; }
    public int IdPrestamista { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public int Dni { get; set; }
    public string NombrePrestatario { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Canal { get; set; } = "WhatsApp";
    public string TipoPlantilla { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public string Estado { get; set; } = "Enviado";
    public string? UrlAccion { get; set; }

    public virtual Prestamista? PrestamistaNavigation { get; set; }
}
