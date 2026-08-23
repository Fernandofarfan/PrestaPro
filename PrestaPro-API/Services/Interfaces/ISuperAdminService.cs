#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PrestaPro.DTOs;

namespace PrestaPro.Services.Interfaces;

public interface ISuperAdminService
{
    Task<SuperAdminDashboardStatsDTO> GetGlobalDashboardStatsAsync(CancellationToken cancellationToken = default);
    Task<List<TenantSummaryDTO>> GetAllTenantsAsync(CancellationToken cancellationToken = default);
    Task<bool> UpdateTenantPlanAsync(UpdateTenantPlanRequestDTO dto, CancellationToken cancellationToken = default);
    Task<bool> ToggleTenantStatusAsync(int idEmpresa, CancellationToken cancellationToken = default);
    Task<bool> UpdateBrandingAsync(int idEmpresa, UpdateTenantBrandingDTO dto, CancellationToken cancellationToken = default);
}
