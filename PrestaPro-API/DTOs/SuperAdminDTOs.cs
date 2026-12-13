#nullable enable
using System;
using System.Collections.Generic;

namespace PrestaPro.DTOs;

public class TenantSummaryDTO
{
    public int IdEmpresa { get; set; }
    public string NombreEmpresa { get; set; } = string.Empty;
    public string AdministradorNombre { get; set; } = string.Empty;
    public string AdministradorEmail { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string PlanSuscripcion { get; set; } = "Enterprise";
    public string EstadoSuscripcion { get; set; } = "Activo";
    public DateTime? FechaVencimientoSuscripcion { get; set; }
    public int LimiteCreditosActivos { get; set; }
    public decimal LimiteEfectivoCobrador { get; set; }
    public int TotalCreditosActivos { get; set; }
    public decimal CapitalColocadoHistorico { get; set; }
    public decimal SaldoEnCalleActivo { get; set; }
    public int TotalCobradoresActivos { get; set; }
    public int TotalPrestatarios { get; set; }
    public bool EsActivo { get; set; } = true;
    public DateTime FechaAlta { get; set; }
}

public class SuperAdminDashboardStatsDTO
{
    public int TotalEmpresasRegistradas { get; set; }
    public int EmpresasActivas { get; set; }
    public int EmpresasSuspendidas { get; set; }
    public int TotalCreditosProcesadosRed { get; set; }
    public decimal VolumenColocadoTotalRed { get; set; }
    public decimal RecaudacionTotalMensualSaaS { get; set; }
    public int TotalUsuariosCobradoresRed { get; set; }
    public List<TenantSummaryDTO> Tenants { get; set; } = new();
}

public class UpdateTenantPlanRequestDTO
{
    public int IdEmpresa { get; set; }
    public string PlanSuscripcion { get; set; } = "Enterprise";
    public string EstadoSuscripcion { get; set; } = "Activo";
    public DateTime? FechaVencimientoSuscripcion { get; set; }
    public int LimiteCreditosActivos { get; set; } = 5000;
    public decimal LimiteEfectivoCobrador { get; set; } = 250000m;
}

public class UpdateTenantBrandingDTO
{
    public string? NombreFantasia { get; set; }
    public string? Cuit { get; set; }
    public string? Direccion { get; set; }
    public string? Telefono { get; set; }
    public string? LogoUrl { get; set; }
    public string? ColorPrimario { get; set; }
}
