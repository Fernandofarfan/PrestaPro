#nullable enable
using System;
using System.Collections.Generic;

namespace PrestaPro.Models;

public partial class Pago
{
    public int IdPago { get; set; }

    public int IdCuota { get; set; }

    public DateTime FecPago { get; set; }

    public int IdMedioPago { get; set; }

    public decimal Saldo { get; set; }

    public string Estado { get; set; } = "Aprobado";

    public decimal Monto { get; set; }

    public decimal Descuento { get; set; }

    public decimal Recargo { get; set; }

    public decimal Cotizacion { get; set; } = 1m;

    public string? Observaciones { get; set; }
    public decimal MontoMora { get; set; } = 0m;
    public decimal MontoInteres { get; set; } = 0m;
    public decimal MontoCapital { get; set; } = 0m;
    public int? IdUsuarioCobrador { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public string? HashComprobante { get; set; }
    public int? IdEntregaBoveda { get; set; }
    public decimal SaldoAFavorGenerado { get; set; } = 0m;
    public decimal SaldoAFavorUtilizado { get; set; } = 0m;
    public byte[]? RowVersion { get; set; }

    public virtual Cuota? IdCuotaNavigation { get; set; }

    public virtual MediosDePago? IdMedioPagoNavigation { get; set; }
}