using System;
using System.ComponentModel.DataAnnotations;

namespace TuCredito.DTOs;

public class RefinanciarPrestamoRequestDTO
{
    [Required]
    public int IdPrestamoAnterior { get; set; }

    [Required]
    [Range(1, 120, ErrorMessage = "La cantidad de cuotas debe estar entre 1 y 120")]
    public int CantidadCuotasNuevas { get; set; }

    [Required]
    [Range(0, 1000, ErrorMessage = "La tasa debe ser mayor o igual a 0")]
    public decimal NuevaTasaInteres { get; set; }

    public int IdSistAmortizacion { get; set; } = 1;
    public int FrecuenciaPago { get; set; } = 1;
    public DateTime? Fecha1erVencimiento { get; set; }
    public decimal? DescuentoQuitaMora { get; set; } = 0;
}

public class RefinanciacionPreviewDTO
{
    public int IdPrestamoOriginal { get; set; }
    public decimal CapitalPendiente { get; set; }
    public decimal InteresesPendientes { get; set; }
    public decimal PunitoriosMora { get; set; }
    public decimal DeudaTotalConsolidada { get; set; }
    public decimal QuitaPropuesta { get; set; }
    public decimal NuevoMontoAFinanciar { get; set; }
    public int CuotasVencidasCount { get; set; }
    public int CuotasPendientesCount { get; set; }
}
