using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations
{
    public class PrestatarioService : IPrestatarioService
    {
        private readonly PrestaProContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ICurrentUserService _currentUser;

        public PrestatarioService(PrestaProContext context, IHttpContextAccessor httpContextAccessor, ICurrentUserService currentUser)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _currentUser = currentUser;
        }

        private bool IsDemoUser()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var name = user?.FindFirst(ClaimTypes.Name)?.Value;
            return name?.ToLower() == "demo";
        }

        private bool IsSeedData(int dni)
        {
            // DNIs del 10000001 al 10000020 son considerados datos semilla protegidos
            return dni >= 10000001 && dni <= 10000020;
        }

        public async Task<int> CrearAsync(Prestatario prestatario, CancellationToken cancellationToken = default)
        {
            if (prestatario == null) throw new ArgumentNullException(nameof(prestatario));

            // La empresa siempre es la del usuario autenticado: nunca se acepta la que envía el cliente.
            if (_currentUser.TenantId > 0)
                prestatario.IdPrestamista = _currentUser.TenantId;
            if (prestatario.IdPrestamista <= 0)
                throw new ArgumentException("No se pudo determinar la empresa del prestatario.");

            if (IsDemoUser() && IsSeedData(prestatario.Dni))
                throw new InvalidOperationException("No se pueden crear prestatarios con DNI reservado para datos de prueba (10000001-10000020).");

            if (string.IsNullOrWhiteSpace(prestatario.Nombre))
                throw new ArgumentException("El nombre es obligatorio.");

            if (prestatario.Nombre.Any(char.IsDigit))
                throw new ArgumentException("El nombre solo puede contener letras.");

            if (prestatario.Dni <= 0)
                throw new ArgumentException("El DNI es inválido.");

            var existe = await _context.Prestatarios.IgnoreQueryFilters()
                .AnyAsync(p => p.Dni == prestatario.Dni && p.IdPrestamista == prestatario.IdPrestamista, cancellationToken);
            if (existe)
                throw new ArgumentException("Ya existe un prestatario con ese DNI en su cartera.");

            if (prestatario.IdGaranteNavigation != null)
            {
                if (string.IsNullOrWhiteSpace(prestatario.IdGaranteNavigation.Dni))
                {
                    prestatario.IdGaranteNavigation = null;
                    prestatario.IdGarante = null;
                }
                else
                {
                    var garanteExistente = await _context.Garantes
                        .FirstOrDefaultAsync(g => g.Dni == prestatario.IdGaranteNavigation.Dni, cancellationToken);

                    if (garanteExistente != null)
                    {
                        prestatario.IdGaranteNavigation = garanteExistente;
                        prestatario.IdGarante = garanteExistente.IdGarante;
                    }
                    else
                    {
                        prestatario.IdGaranteNavigation.EsActivo = true;
                        prestatario.IdGaranteNavigation.IdPrestamista = prestatario.IdPrestamista;
                    }
                }
            }

            await _context.Prestatarios.AddAsync(prestatario, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return prestatario.Dni;
        }

        public async Task<bool> ActualizarAsync(int dni, PrestatarioUpdateDTO dto, CancellationToken cancellationToken = default)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));

            if (dni <= 0)
                throw new ArgumentException("DNI inválido.");

            if (IsDemoUser() && IsSeedData(dni))
                throw new InvalidOperationException("No se pueden modificar los prestatarios de prueba protegidos.");

            var existente = await _context.Prestatarios.FirstOrDefaultAsync(p => p.Dni == dni && p.IdPrestamista == _currentUser.TenantId, cancellationToken);
            if (existente == null)
                throw new ArgumentException("Prestatario no encontrado.");

            if (dto.Nombre.Any(char.IsDigit))
                throw new ArgumentException("El nombre solo puede contener letras.");

            existente.Nombre = dto.Nombre;
            existente.Apellido = dto.Apellido;
            existente.Correo = dto.Correo;
            existente.Telefono = dto.Telefono;
            existente.Domicilio = dto.Domicilio;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> CambiarEstadoAsync(int dni, bool activo, CancellationToken cancellationToken = default)
        {
            if (dni <= 0)
                throw new ArgumentException("DNI inválido.");

            if (IsDemoUser() && IsSeedData(dni))
                throw new InvalidOperationException("No se puede cambiar el estado de los prestatarios de prueba protegidos.");

            var existente = await _context.Prestatarios.FirstOrDefaultAsync(p => p.Dni == dni && p.IdPrestamista == _currentUser.TenantId, cancellationToken);
            if (existente == null)
                throw new ArgumentException("Prestatario no encontrado.");

            existente.EsActivo = activo;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<Prestatario?> ObtenerPorDniAsync(int dni, CancellationToken cancellationToken = default)
        {
            if (dni <= 0)
                throw new ArgumentException("DNI inválido.");

            return await _context.Prestatarios.FirstOrDefaultAsync(p => p.Dni == dni && p.IdPrestamista == _currentUser.TenantId, cancellationToken);
        }

        public async Task<List<Prestatario>> ObtenerConFiltrosAsync(PrestatarioDTO filtro, CancellationToken cancellationToken = default)
        {
            filtro ??= new PrestatarioDTO();

            var query = _context.Prestatarios
                .Where(p => p.IdPrestamista == _currentUser.TenantId)
                .AsQueryable();

            // Si viene DNI exacto, filtramos por él (prioridad alta)
            if (filtro.Dni.HasValue && filtro.Dni.Value > 0)
                query = query.Where(p => p.Dni == filtro.Dni.Value);

            if (!string.IsNullOrWhiteSpace(filtro.Nombre))
            {
                var terms = filtro.Nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                foreach (var term in terms)
                {
                    query = query.Where(p => 
                        p.Nombre.Contains(term) || 
                        p.Apellido.Contains(term) ||
                        p.Dni.ToString().Contains(term));
                }
            }

            if (filtro.EsActivo.HasValue)
                query = query.Where(p => p.EsActivo == filtro.EsActivo.Value);

            return await query.ToListAsync(cancellationToken);
        }
    }
}
