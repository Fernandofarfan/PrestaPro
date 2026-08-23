using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PrestaPro.Models;

[Table("EntregasBoveda")]
public class EntregaBoveda
{
    [Key]
    public int IdEntrega { get; set; }

    [Required]
    public int IdEmpresa { get; set; }

    [Required]
    public int IdCobrador { get; set; }

    [Required]
    public int IdSupervisor { get; set; }

    [Required]
    [MaxLength(30)]
    public string NumeroActa { get; set; } = string.Empty;

    public DateTime FechaHora { get; set; } = DateTime.UtcNow;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal MontoEfectivo { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal MontoDigital { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TotalRendido { get; set; }

    public int CantidadCobros { get; set; }

    [MaxLength(30)]
    public string Estado { get; set; } = "Aprobado"; // Aprobado, Observado, Anulado

    [MaxLength(500)]
    public string? Observaciones { get; set; }

    [MaxLength(100)]
    public string? HashComprobante { get; set; }

    [ForeignKey("IdCobrador")]
    public virtual Prestamista? Cobrador { get; set; }

    [ForeignKey("IdSupervisor")]
    public virtual Prestamista? Supervisor { get; set; }
}
