#nullable enable
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PrestaPro.DTOs;

public class PagoCascadaRequestDTO
{
    [Required(ErrorMessage = "El ID de préstamo es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "ID de préstamo inválido.")]
    public int IdPrestamo { get; set; }

    [Required(ErrorMessage = "El monto total a cobrar es obligatorio.")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El monto a cobrar debe ser mayor a cero.")]
    public decimal MontoTotal { get; set; }

    public int IdMedioPago { get; set; } = 1;

    public DateTime? FechaPago { get; set; }

    [StringLength(300, ErrorMessage = "Las observaciones no pueden exceder 300 caracteres.")]
    public string? Observaciones { get; set; }
}

public class PagoCascadaResponseDTO
{
    public int IdPrestamo { get; set; }
    public decimal MontoTotalAbonado { get; set; }
    public decimal MontoMoraTotal { get; set; }
    public decimal MontoInteresTotal { get; set; }
    public decimal MontoCapitalTotal { get; set; }
    public int CuotasCanceladasCount { get; set; }
    public int CuotasParcialesCount { get; set; }
    public decimal SaldoRestantePrestamo { get; set; }
    public bool PrestamoFinalizado { get; set; }
    public List<PagoDetalleCascadaDTO> DetallePagos { get; set; } = new();
    public string Mensaje { get; set; } = string.Empty;
}

public class PagoDetalleCascadaDTO
{
    public int IdPago { get; set; }
    public int IdCuota { get; set; }
    public int NroCuota { get; set; }
    public decimal MontoAplicado { get; set; }
    public decimal MoraImputada { get; set; }
    public decimal InteresImputado { get; set; }
    public decimal CapitalImputado { get; set; }
    public decimal SaldoRestanteCuota { get; set; }
    public bool CuotaTotalmenteSaldada { get; set; }
}
