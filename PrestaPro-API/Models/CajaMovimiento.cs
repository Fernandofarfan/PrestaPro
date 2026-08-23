#nullable enable
using System;

namespace PrestaPro.Models;

public partial class CajaMovimiento
{
    public int IdMovimiento { get; set; }
    public int IdPrestamista { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Today;
    public string Tipo { get; set; } = "Ingreso"; // "Ingreso" o "Egreso"
    public string Concepto { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public int? IdMedioPago { get; set; }
    public string? MedioPago { get; set; } = "Efectivo";
    public int? IdPrestamo { get; set; }
    public int? IdPago { get; set; }
    public int? IdCierreCaja { get; set; }
    public string? Observaciones { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public byte[]? RowVersion { get; set; }

    public virtual Prestamista? PrestamistaNavigation { get; set; }
    public virtual Prestamo? PrestamoNavigation { get; set; }
    public virtual Pago? PagoNavigation { get; set; }
    public virtual CierreCaja? CierreCajaNavigation { get; set; }
}
