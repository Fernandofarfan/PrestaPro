#nullable enable
using System;
using System.Collections.Generic;

namespace PrestaPro.Models;

public partial class Prestamo
{
    public int IdPrestamo { get; set; }

    public int IdPrestamista { get; set; }

    public int DniPrestatario { get; set; }

    public decimal MontoOtorgado { get; set; }

    public decimal SaldoRestante { get; set; }

    public int CantidadCtas { get; set; }

    public int IdEstado { get; set; }

    public decimal TasaInteres { get; set; }

    public DateTime? FechaFinEstimada { get; set; }

    public DateTime FechaOtorgamiento { get; set; }

    public DateTime Fec1erVto { get; set; }

    public int IdSistAmortizacion { get; set; }

    public string Moneda { get; set; } = "ARS";

    public int FrecuenciaPago { get; set; } = 1; // 1 = Mensual, 2 = Quincenal, 3 = Semanal, 4 = Diario

    public bool ExcluirDomingos { get; set; } = false;

    public decimal? TasaMoraDiaria { get; set; }

    public int? DiasGracia { get; set; }

    public bool ExcluirFeriados { get; set; } = true;

    public decimal GastosAdministrativos { get; set; } = 0m;

    public decimal SeguroVida { get; set; } = 0m;

    public string? HashContrato { get; set; }

    public string? Notas { get; set; }
    public byte[]? RowVersion { get; set; }

    public virtual ICollection<Cuota> Cuota { get; set; } = new List<Cuota>();

    public virtual Prestatario? DniPrestatarioNavigation { get; set; }

    public virtual EstadosPrestamo? IdEstadoNavigation { get; set; }

    public virtual Prestamista? IdPrestamistaNavigation { get; set; }

    public virtual SistAmortizacion? IdSistAmortizacionNavigation { get; set; }
}