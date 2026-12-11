#nullable enable
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace PrestaPro.Security;

public interface ICurrentUserService
{
    int PrestamistaId { get; }
    string Rol { get; }
    string Sucursal { get; }
    int EmpresaId { get; }
    int TenantId { get; }
    bool IsAdmin { get; }
    bool IsSupervisor { get; }
    bool IsCobrador { get; }
    bool IsCajero { get; }
}

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int PrestamistaId
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return 0;

            var idClaim = user.FindFirst("IdPrestamista")?.Value
                          ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(idClaim, out var id) ? id : 0;
        }
    }

    public string Rol
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return "Guest";

            return user.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
        }
    }

    public string Sucursal
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            return user?.FindFirst("Sucursal")?.Value ?? "Casa Central";
        }
    }

    public int EmpresaId
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var empClaim = user?.FindFirst("EmpresaId")?.Value;
            return int.TryParse(empClaim, out var empId) ? empId : PrestamistaId;
        }
    }

    public int TenantId => EmpresaId > 0 ? EmpresaId : PrestamistaId;

    public bool IsAdmin => Rol.Equals("Admin", System.StringComparison.OrdinalIgnoreCase);
    public bool IsSupervisor => Rol.Equals("Supervisor", System.StringComparison.OrdinalIgnoreCase);
    public bool IsCobrador => Rol.Equals("Cobrador", System.StringComparison.OrdinalIgnoreCase);
    public bool IsCajero => Rol.Equals("Cajero", System.StringComparison.OrdinalIgnoreCase);
}
