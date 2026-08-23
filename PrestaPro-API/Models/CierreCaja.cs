#nullable enable
using System;

namespace PrestaPro.Models;

public class CierreCaja
{
    public int IdCierre { get; set; }
    public int IdPrestamista { get; set; }
    public DateTime FechaCierre { get; set; } = DateTime.Today;
    public decimal SaldoInicial { get; set; }
    public decimal TotalIngresos { get; set; }
    public decimal TotalEgresos { get; set; }
    public decimal SaldoTeoricoSistema { get; set; }
    public decimal SaldoFisicoDeclarado { get; set; }
    public decimal Diferencia { get; set; } // SaldoFisicoDeclarado - SaldoTeoricoSistema (+ Sobrante, - Faltante)
    public string Estado { get; set; } = "Cerrado"; // "Abierto", "Cerrado", "Auditado"
    public string? Observaciones { get; set; }
    public int? IdUsuarioCierre { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public virtual Prestamista? PrestamistaNavigation { get; set; }
}
