#nullable enable
using System;
using System.Collections.Generic;

namespace PrestaPro.Models;

public partial class Prestamista
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public bool EsActivo { get; set; } = true;
    public string? Correo { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string ContraseniaHash { get; set; } = string.Empty;
    public string? NombreFantasia { get; set; }
    public string? Cuit { get; set; }
    public string? Direccion { get; set; }
    public string? Telefono { get; set; }
    public decimal TasaMoraDiaria { get; set; } = 1.0m;
    public int DiasGracia { get; set; } = 0;
    public string? PoliticaCobranza { get; set; }
    public string? ResetPasswordToken { get; set; }
    public DateTime? ResetPasswordTokenExpiration { get; set; }

    public string Rol { get; set; } = "Admin"; // "Admin", "Supervisor", "Cajero", "Cobrador", "SuperAdmin"
    public string? Sucursal { get; set; } = "Casa Central";
    public int? EmpresaId { get; set; }

    // Security & Anti-Brute-Force
    public int IntentosFallidos { get; set; } = 0;
    public DateTime? BloqueadoHasta { get; set; }

    // SaaS & Monetization Fields
    public string PlanSuscripcion { get; set; } = "Enterprise"; // "Basico", "Pro", "Enterprise"
    public string EstadoSuscripcion { get; set; } = "Activo"; // "Activo", "Prueba", "Suspendido", "Vencido"
    public DateTime? FechaVencimientoSuscripcion { get; set; }
    public int LimiteCreditosActivos { get; set; } = 5000;
    public decimal LimiteEfectivoCobrador { get; set; } = 250000m;

    // White-label Branding
    public string? LogoUrl { get; set; }
    public string? ColorPrimario { get; set; } = "#10b981"; // Emerald default

    public virtual ICollection<Prestamo> Prestamos { get; set; } = new List<Prestamo>();
    public virtual ICollection<CajaMovimiento> MovimientosCaja { get; set; } = new List<CajaMovimiento>();
    public virtual ICollection<CierreCaja> CierresCaja { get; set; } = new List<CierreCaja>();
    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public virtual ICollection<EntregaBoveda> EntregasBoveda { get; set; } = new List<EntregaBoveda>();
}