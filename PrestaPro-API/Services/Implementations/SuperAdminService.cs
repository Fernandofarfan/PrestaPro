#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations;

public class SuperAdminService : ISuperAdminService
{
    private readonly PrestaProContext _context;

    public SuperAdminService(PrestaProContext context)
    {
        _context = context;
    }

    public async Task<SuperAdminDashboardStatsDTO> GetGlobalDashboardStatsAsync(CancellationToken cancellationToken = default)
    {
        var tenants = await GetAllTenantsAsync(cancellationToken);

        var totalEmpresas = tenants.Count;
        var activas = tenants.Count(t => t.EsActivo && t.EstadoSuscripcion == "Activo");
        var suspendidas = tenants.Count(t => !t.EsActivo || t.EstadoSuscripcion == "Suspendido");

        var volumenColocado = await _context.Prestamos
            .Where(p => p.IdEstado != 3) // No eliminados
            .SumAsync(p => p.MontoOtorgado, cancellationToken);

        var totalCreditos = await _context.Prestamos
            .Where(p => p.IdEstado != 3)
            .CountAsync(cancellationToken);

        var totalCobradores = await _context.Prestamistas
            .Where(p => p.Rol == "Cobrador" && p.EsActivo)
            .CountAsync(cancellationToken);

        // Facturación SaaS estimada según planes
        decimal mensualSaaS = tenants.Sum(t => t.PlanSuscripcion switch
        {
            "Enterprise" => 149000m,
            "Pro" => 79000m,
            _ => 39000m
        });

        return new SuperAdminDashboardStatsDTO
        {
            TotalEmpresasRegistradas = totalEmpresas,
            EmpresasActivas = activas,
            EmpresasSuspendidas = suspendidas,
            TotalCreditosProcesadosRed = totalCreditos,
            VolumenColocadoTotalRed = volumenColocado,
            RecaudacionTotalMensualSaaS = mensualSaaS,
            TotalUsuariosCobradoresRed = totalCobradores,
            Tenants = tenants
        };
    }

    public async Task<List<TenantSummaryDTO>> GetAllTenantsAsync(CancellationToken cancellationToken = default)
    {
        var adminEmpresas = await _context.Prestamistas
            .Where(p => p.EmpresaId == p.Id || p.EmpresaId == null || p.Rol == "Admin")
            .ToListAsync(cancellationToken);

        var empresasIds = adminEmpresas.Select(e => e.EmpresaId ?? e.Id).Distinct().ToList();

        var prestamos = await _context.Prestamos
            .Where(p => empresasIds.Contains(p.IdPrestamista) && p.IdEstado != 3)
            .ToListAsync(cancellationToken);

        var prestatarios = await _context.Prestatarios
            .Where(p => empresasIds.Contains(p.IdPrestamista))
            .ToListAsync(cancellationToken);

        var usuarios = await _context.Prestamistas
            .Where(p => empresasIds.Contains(p.EmpresaId ?? p.Id))
            .ToListAsync(cancellationToken);

        var resultado = new List<TenantSummaryDTO>();

        foreach (var admin in adminEmpresas)
        {
            var tenantId = admin.EmpresaId ?? admin.Id;
            var loansTenant = prestamos.Where(p => p.IdPrestamista == tenantId).ToList();
            var loansActivos = loansTenant.Where(p => p.IdEstado == 1).ToList();

            var cobradoresCount = usuarios.Count(u => (u.EmpresaId == tenantId || u.Id == tenantId) && (u.Rol == "Cobrador" || u.Rol == "Operador") && u.EsActivo);
            var prestatariosCount = prestatarios.Count(p => p.IdPrestamista == tenantId);

            var nombreEmpresa = !string.IsNullOrWhiteSpace(admin.NombreFantasia)
                ? admin.NombreFantasia
                : $"{admin.Nombre} {admin.Apellido}".Trim();

            resultado.Add(new TenantSummaryDTO
            {
                IdEmpresa = tenantId,
                NombreEmpresa = nombreEmpresa,
                AdministradorNombre = $"{admin.Nombre} {admin.Apellido}".Trim(),
                AdministradorEmail = admin.Correo ?? "",
                Usuario = admin.Usuario,
                Telefono = admin.Telefono,
                PlanSuscripcion = admin.PlanSuscripcion ?? "Enterprise",
                EstadoSuscripcion = admin.EstadoSuscripcion ?? (admin.EsActivo ? "Activo" : "Suspendido"),
                FechaVencimientoSuscripcion = admin.FechaVencimientoSuscripcion ?? DateTime.UtcNow.AddYears(1),
                TotalCreditosActivos = loansActivos.Count,
                CapitalColocadoHistorico = loansTenant.Sum(p => p.MontoOtorgado),
                SaldoEnCalleActivo = loansActivos.Sum(p => p.SaldoRestante),
                TotalCobradoresActivos = cobradoresCount,
                TotalPrestatarios = prestatariosCount,
                EsActivo = admin.EsActivo,
                FechaAlta = DateTime.UtcNow.AddMonths(-3) // Estimada
            });
        }

        return resultado.OrderByDescending(t => t.CapitalColocadoHistorico).ToList();
    }

    public async Task<bool> UpdateTenantPlanAsync(UpdateTenantPlanRequestDTO dto, CancellationToken cancellationToken = default)
    {
        if (dto == null || dto.IdEmpresa <= 0) throw new ArgumentException("Empresa inválida.");

        var admin = await _context.Prestamistas
            .FirstOrDefaultAsync(p => p.Id == dto.IdEmpresa || (p.EmpresaId == dto.IdEmpresa && p.Rol == "Admin"), cancellationToken);

        if (admin == null) throw new ArgumentException("Empresa no encontrada.");

        admin.PlanSuscripcion = dto.PlanSuscripcion;
        admin.EstadoSuscripcion = dto.EstadoSuscripcion;
        admin.FechaVencimientoSuscripcion = dto.FechaVencimientoSuscripcion;
        admin.LimiteCreditosActivos = dto.LimiteCreditosActivos;
        admin.LimiteEfectivoCobrador = dto.LimiteEfectivoCobrador;

        if (dto.EstadoSuscripcion == "Suspendido")
        {
            admin.EsActivo = false;
        }
        else if (dto.EstadoSuscripcion == "Activo")
        {
            admin.EsActivo = true;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ToggleTenantStatusAsync(int idEmpresa, CancellationToken cancellationToken = default)
    {
        if (idEmpresa <= 0) throw new ArgumentException("Empresa inválida.");

        var admin = await _context.Prestamistas
            .FirstOrDefaultAsync(p => p.Id == idEmpresa || (p.EmpresaId == idEmpresa && p.Rol == "Admin"), cancellationToken);

        if (admin == null) throw new ArgumentException("Empresa no encontrada.");

        admin.EsActivo = !admin.EsActivo;
        admin.EstadoSuscripcion = admin.EsActivo ? "Activo" : "Suspendido";

        // Actualizar todos los usuarios miembros de esa empresa
        var miembros = await _context.Prestamistas
            .Where(p => p.EmpresaId == idEmpresa)
            .ToListAsync(cancellationToken);

        foreach (var m in miembros)
        {
            m.EsActivo = admin.EsActivo;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateBrandingAsync(int idEmpresa, UpdateTenantBrandingDTO dto, CancellationToken cancellationToken = default)
    {
        if (idEmpresa <= 0) throw new ArgumentException("Empresa inválida.");

        var admin = await _context.Prestamistas
            .FirstOrDefaultAsync(p => p.Id == idEmpresa || (p.EmpresaId == idEmpresa && p.Rol == "Admin"), cancellationToken);

        if (admin == null) throw new ArgumentException("Empresa no encontrada.");

        if (dto.NombreFantasia != null) admin.NombreFantasia = dto.NombreFantasia.Trim();
        if (dto.Cuit != null) admin.Cuit = dto.Cuit.Trim();
        if (dto.Direccion != null) admin.Direccion = dto.Direccion.Trim();
        if (dto.Telefono != null) admin.Telefono = dto.Telefono.Trim();
        if (dto.LogoUrl != null) admin.LogoUrl = dto.LogoUrl;
        if (dto.ColorPrimario != null) admin.ColorPrimario = dto.ColorPrimario;

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
