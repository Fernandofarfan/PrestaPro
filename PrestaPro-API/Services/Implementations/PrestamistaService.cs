#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PrestaPro.Core;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations
{
    public class PrestamistaService : IPrestamistaService
    {
        private readonly PrestaProContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IMapper _mapper;
        private readonly IEmailService _emailService;
        private readonly JwtTokenGenerator _jwtTokenGenerator;
        private readonly PlatformSettings _platformSettings;

        public PrestamistaService(
            PrestaProContext context,
            IHttpContextAccessor httpContextAccessor,
            IMapper mapper,
            IEmailService emailService,
            JwtTokenGenerator jwtTokenGenerator,
            PlatformSettings? platformSettings = null)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _mapper = mapper;
            _emailService = emailService;
            _jwtTokenGenerator = jwtTokenGenerator;
            _platformSettings = platformSettings ?? new PlatformSettings();
        }

        public async Task<Prestamista?> LoginAsync(string email, string contrasenia, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(email)) return null;
            if (string.IsNullOrWhiteSpace(contrasenia)) return null;

            var cred = email.Trim();

            var prestamista = await _context.Prestamistas
                .FirstOrDefaultAsync(p => p.Usuario == cred || p.Correo == cred, cancellationToken);

            if (prestamista == null || !prestamista.EsActivo) return null;

            // Verificar si la cuenta está temporalmente bloqueada por exceso de intentos
            if (prestamista.BloqueadoHasta.HasValue && prestamista.BloqueadoHasta.Value > DateTime.UtcNow)
            {
                var minutosRestantes = (int)Math.Ceiling((prestamista.BloqueadoHasta.Value - DateTime.UtcNow).TotalMinutes);
                throw new InvalidOperationException($"Cuenta bloqueada temporalmente por demasiados intentos fallidos. Intente nuevamente en {minutosRestantes} minuto(s).");
            }

            bool isValid = false;
            try
            {
                isValid = PasswordHasher.Verify(contrasenia, prestamista.ContraseniaHash);
            }
            catch
            {
                isValid = false;
            }

            if (!isValid)
            {
                prestamista.IntentosFallidos += 1;
                if (prestamista.IntentosFallidos >= 5)
                {
                    prestamista.BloqueadoHasta = DateTime.UtcNow.AddMinutes(15);
                }
                await _context.SaveChangesAsync(cancellationToken);
                return null;
            }

            // Inicio de sesión exitoso: reiniciar contador de fallos
            if (prestamista.IntentosFallidos > 0 || prestamista.BloqueadoHasta.HasValue)
            {
                prestamista.IntentosFallidos = 0;
                prestamista.BloqueadoHasta = null;
                await _context.SaveChangesAsync(cancellationToken);
            }

            return prestamista;
        }

        public async Task<AuthResponseDTO?> LoginConTokensAsync(string email, string contrasenia, CancellationToken cancellationToken = default)
        {
            var prestamista = await LoginAsync(email, contrasenia, cancellationToken);
            if (prestamista == null) return null;

            var token = _jwtTokenGenerator.GenerateToken(
                prestamista.Id,
                prestamista.Usuario,
                prestamista.Rol ?? "Admin",
                prestamista.Sucursal,
                prestamista.EmpresaId
            );

            var (refreshToken, refreshTokenPlano) = _jwtTokenGenerator.GenerateRefreshToken(prestamista.Id);

            _context.RefreshTokens.Add(refreshToken);
            await _context.SaveChangesAsync(cancellationToken);

            var responseDto = await MapToResponseConSuscripcionAsync(prestamista, cancellationToken);

            return new AuthResponseDTO
            {
                Token = token,
                RefreshToken = refreshTokenPlano,
                Prestamista = responseDto
            };
        }

        private Task<RefreshToken?> BuscarRefreshTokenAsync(string tokenPlano, CancellationToken cancellationToken)
        {
            var valor = tokenPlano.Trim();
            var hash = PasswordHasher.HashToken(valor);

            // Los tokens emitidos antes del hasheo se guardaban en texto plano: se aceptan hasta su vencimiento
            // y se reemplazan por uno hasheado en la siguiente rotación.
            return _context.RefreshTokens
                .Include(r => r.PrestamistaNavigation)
                .FirstOrDefaultAsync(r => r.Token == hash || r.Token == valor, cancellationToken);
        }

        public async Task<AuthResponseDTO?> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(refreshToken)) return null;

            var existingToken = await BuscarRefreshTokenAsync(refreshToken, cancellationToken);
            if (existingToken == null || existingToken.PrestamistaNavigation == null) return null;

            if (existingToken.IsRevoked && existingToken.ReplacedByToken != null)
            {
                // Reutilización de un token ya rotado: indica robo de sesión, se revocan todas las sesiones del usuario.
                var sesionesActivas = await _context.RefreshTokens
                    .Where(r => r.PrestamistaId == existingToken.PrestamistaId && r.RevokedAt == null)
                    .ToListAsync(cancellationToken);
                foreach (var sesion in sesionesActivas)
                {
                    sesion.RevokedAt = DateTime.UtcNow;
                }
                await _context.SaveChangesAsync(cancellationToken);
                return null;
            }

            if (!existingToken.IsActive) return null;

            var prestamista = existingToken.PrestamistaNavigation;
            if (!prestamista.EsActivo) return null;

            // Revocar el token actual y generar uno nuevo (Token Rotation)
            var (newRefreshToken, newRefreshTokenPlano) = _jwtTokenGenerator.GenerateRefreshToken(prestamista.Id);
            existingToken.RevokedAt = DateTime.UtcNow;
            existingToken.ReplacedByToken = newRefreshToken.Token;

            _context.RefreshTokens.Add(newRefreshToken);
            await _context.SaveChangesAsync(cancellationToken);

            var newJwtToken = _jwtTokenGenerator.GenerateToken(
                prestamista.Id,
                prestamista.Usuario,
                prestamista.Rol ?? "Admin",
                prestamista.Sucursal,
                prestamista.EmpresaId
            );

            return new AuthResponseDTO
            {
                Token = newJwtToken,
                RefreshToken = newRefreshTokenPlano,
                Prestamista = await MapToResponseConSuscripcionAsync(prestamista, cancellationToken)
            };
        }

        public async Task<bool> RevokeTokenAsync(string token, int prestamistaId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;

            var existingToken = await BuscarRefreshTokenAsync(token, cancellationToken);
            if (existingToken == null || existingToken.PrestamistaId != prestamistaId || !existingToken.IsActive) return false;

            existingToken.RevokedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<Prestamista?> ObtenerPrestamistaPorEmailAsync(string email, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(email)) return null;

            return await _context.Prestamistas
                .FirstOrDefaultAsync(p => p.Correo == email, cancellationToken);
        }

        public async Task<Prestamista?> ObtenerPrestamistaPorIdAsync(int idPrestamista, CancellationToken cancellationToken = default)
        {
            if (idPrestamista <= 0) return null;

            return await _context.Prestamistas
                .FirstOrDefaultAsync(p => p.Id == idPrestamista, cancellationToken);
        }

        public async Task<int> RegistrarPrestamistaAsync(PrestamistaRegisterDto dto, CancellationToken cancellationToken = default)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));

            if (string.IsNullOrWhiteSpace(dto.Correo))
                throw new ArgumentException("El correo es obligatorio.");

            if (string.IsNullOrWhiteSpace(dto.Usuario))
                throw new ArgumentException("El usuario es obligatorio.");

            if (string.IsNullOrWhiteSpace(dto.Contrasenia))
                throw new ArgumentException("La contraseña es obligatoria.");

            var existeEmail = await _context.Prestamistas.AnyAsync(p => p.Correo == dto.Correo, cancellationToken);
            if (existeEmail)
                throw new ArgumentException("El correo ya está registrado.");

            var existeUsuario = await _context.Prestamistas.AnyAsync(p => p.Usuario == dto.Usuario, cancellationToken);
            if (existeUsuario)
                throw new ArgumentException("El nombre de usuario ya está registrado.");

            var prestamista = _mapper.Map<Prestamista>(dto);
            prestamista.ContraseniaHash = PasswordHasher.Hash(dto.Contrasenia);
            prestamista.TasaMoraDiaria = 1.0m;
            prestamista.DiasGracia = 0;
            prestamista.Rol = "Admin";
            prestamista.Sucursal = "Casa Central";
            prestamista.PlanSuscripcion = "Starter";

            if (_platformSettings.TrialDays > 0)
            {
                prestamista.EstadoSuscripcion = "Prueba";
                prestamista.FechaVencimientoSuscripcion = DateTime.UtcNow.AddDays(_platformSettings.TrialDays);
            }
            else
            {
                // Despliegue on-premise / licencia: la empresa queda activa hasta que
                // el SuperAdmin le asigne un plan o la suspenda.
                prestamista.EstadoSuscripcion = "Activo";
                prestamista.FechaVencimientoSuscripcion = null;
            }

            _context.Prestamistas.Add(prestamista);
            await _context.SaveChangesAsync(cancellationToken);

            prestamista.EmpresaId = prestamista.Id;
            await _context.SaveChangesAsync(cancellationToken);

            return prestamista.Id;
        }

        public Task<int> ObtenerIdUsuarioLogueado(CancellationToken cancellationToken = default)
        {
            var claim = _httpContextAccessor.HttpContext?.User?.FindFirst("IdPrestamista")
                        ?? _httpContextAccessor.HttpContext?.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);

            if (claim == null)
                throw new ArgumentException("No se pudo obtener el IdPrestamista del token.");

            if (!int.TryParse(claim.Value, out var id) || id <= 0)
                throw new ArgumentException("El IdPrestamista del token no es válido.");

            return Task.FromResult(id);
        }

        public async Task<bool> UpdatePerfilAsync(int id, PrestamistaUpdateDTO dto, CancellationToken cancellationToken = default)
        {
            if (id <= 0) throw new ArgumentException("ID inválido.");
            if (dto == null) throw new ArgumentNullException(nameof(dto));

            var prestamista = await _context.Prestamistas.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
            if (prestamista == null) throw new ArgumentException("Prestamista no encontrado.");

            // GUARD: PROTECCIÓN CUENTA DEMO
            if (prestamista.Usuario.ToLower() == "demo")
            {
                if (!string.IsNullOrWhiteSpace(dto.NuevaContrasenia) || 
                    (!string.IsNullOrWhiteSpace(dto.Email) && dto.Email != prestamista.Correo) ||
                    (!string.IsNullOrWhiteSpace(dto.Usuario) && dto.Usuario != prestamista.Usuario))
                {
                    throw new InvalidOperationException("No se permite modificar credenciales en la cuenta DEMO.");
                }
            }

            // Validar duplicados si quiere cambiar correo/usuario
            if (!string.IsNullOrWhiteSpace(dto.Email) && dto.Email != prestamista.Correo)
            {
                var existeEmail = await _context.Prestamistas
                    .AnyAsync(p => p.Correo == dto.Email && p.Id != id, cancellationToken);

                if (existeEmail) throw new ArgumentException("El correo ya está registrado.");
            }

            if (!string.IsNullOrWhiteSpace(dto.Usuario) && dto.Usuario != prestamista.Usuario)
            {
                var existeUsuario = await _context.Prestamistas
                    .AnyAsync(p => p.Usuario == dto.Usuario && p.Id != id, cancellationToken);

                if (existeUsuario) throw new ArgumentException("El usuario ya está registrado.");
            }

            if (!string.IsNullOrWhiteSpace(dto.Nombre)) prestamista.Nombre = dto.Nombre;
            if (!string.IsNullOrWhiteSpace(dto.Apellido)) prestamista.Apellido = dto.Apellido;
            if (!string.IsNullOrWhiteSpace(dto.Usuario)) prestamista.Usuario = dto.Usuario;
            if (!string.IsNullOrWhiteSpace(dto.Email)) prestamista.Correo = dto.Email;

            // Datos de la empresa y políticas
            if (dto.NombreFantasia != null) prestamista.NombreFantasia = dto.NombreFantasia;
            if (dto.Cuit != null) prestamista.Cuit = dto.Cuit;
            if (dto.Direccion != null) prestamista.Direccion = dto.Direccion;
            if (dto.Telefono != null) prestamista.Telefono = dto.Telefono;
            if (dto.TasaMoraDiaria.HasValue) prestamista.TasaMoraDiaria = dto.TasaMoraDiaria.Value;
            if (dto.DiasGracia.HasValue) prestamista.DiasGracia = dto.DiasGracia.Value;
            if (dto.PoliticaCobranza != null) prestamista.PoliticaCobranza = dto.PoliticaCobranza;

            if (!string.IsNullOrWhiteSpace(dto.NuevaContrasenia))
            {
                if (string.IsNullOrWhiteSpace(dto.ContraseniaActual))
                    throw new ArgumentException("Debe ingresar la contraseña actual para cambiarla.");

                if (!PasswordHasher.Verify(dto.ContraseniaActual, prestamista.ContraseniaHash))
                    throw new ArgumentException("La contraseña actual es incorrecta.");

                prestamista.ContraseniaHash = PasswordHasher.Hash(dto.NuevaContrasenia);

                // Revocar tokens de sesión activos por seguridad
                var activeTokens = await _context.RefreshTokens
                    .Where(r => r.PrestamistaId == prestamista.Id && r.RevokedAt == null)
                    .ToListAsync(cancellationToken);
                foreach (var tok in activeTokens)
                {
                    tok.RevokedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task GenerarTokenRecuperacionAsync(string correoOUsuario, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(correoOUsuario)) throw new ArgumentException("Ingrese su correo o usuario.");

            var cred = correoOUsuario.Trim();
            var prestamista = await _context.Prestamistas
                .FirstOrDefaultAsync(p => p.Correo == cred || p.Usuario == cred, cancellationToken);

            if (prestamista == null)
            {
                return;
            }

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            prestamista.ResetPasswordToken = PasswordHasher.HashToken(token);
            prestamista.ResetPasswordTokenExpiration = DateTime.UtcNow.AddHours(1);

            await _context.SaveChangesAsync(cancellationToken);

            try
            {
                if (!string.IsNullOrWhiteSpace(prestamista.Correo))
                {
                    await _emailService.SendEmailAsync(
                        prestamista.Correo,
                        "PrestaPro - Recuperación de Contraseña",
                        $"<p>Hola {prestamista.Nombre},</p><p>Tu código de recuperación es: <strong>{token}</strong></p><p>Este código expira en 1 hora.</p>"
                    );
                }
            }
            catch
            {
                // Fallback silencioso si SMTP no está configurado
            }
        }

        public async Task<bool> ResetearPasswordAsync(string token, string nuevaContrasenia, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(token)) throw new ArgumentException("Token inválido.");
            if (string.IsNullOrWhiteSpace(nuevaContrasenia)) throw new ArgumentException("Ingrese la nueva contraseña.");

            var hashedToken = PasswordHasher.HashToken(token.Trim());
            var prestamista = await _context.Prestamistas
                .FirstOrDefaultAsync(p => p.ResetPasswordToken == hashedToken || p.ResetPasswordToken == token, cancellationToken);

            if (prestamista == null)
                throw new ArgumentException("El código de recuperación es inválido.");

            if (!prestamista.ResetPasswordTokenExpiration.HasValue || prestamista.ResetPasswordTokenExpiration.Value < DateTime.UtcNow)
                throw new ArgumentException("El código de recuperación ha expirado.");

            prestamista.ContraseniaHash = PasswordHasher.Hash(nuevaContrasenia);
            prestamista.ResetPasswordToken = null;
            prestamista.ResetPasswordTokenExpiration = null;

            // Revocar tokens de sesión activos por seguridad tras reset
            var activeTokens = await _context.RefreshTokens
                .Where(r => r.PrestamistaId == prestamista.Id && r.RevokedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var tok in activeTokens)
            {
                tok.RevokedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<List<MiembroEquipoDTO>> ObtenerEquipoAsync(int empresaId, CancellationToken cancellationToken = default)
        {
            if (empresaId <= 0) return new List<MiembroEquipoDTO>();

            var miembros = await _context.Prestamistas
                .Where(p => p.EmpresaId == empresaId || p.Id == empresaId)
                .OrderBy(p => p.Nombre)
                .ToListAsync(cancellationToken);

            return miembros.Select(m => new MiembroEquipoDTO
            {
                Id = m.Id,
                Nombre = m.Nombre,
                Apellido = m.Apellido,
                Usuario = m.Usuario,
                Correo = m.Correo ?? "",
                Rol = m.Rol ?? "Cobrador",
                Sucursal = m.Sucursal ?? "Casa Central",
                EsActivo = m.EsActivo
            }).ToList();
        }

        private static readonly string[] RolesEquipo = { "Admin", "Supervisor", "Cajero", "Cobrador" };

        private static string NormalizarRolEquipo(string? rol)
        {
            var encontrado = RolesEquipo.FirstOrDefault(r => r.Equals(rol?.Trim(), StringComparison.OrdinalIgnoreCase));
            return encontrado ?? throw new ArgumentException("Rol inválido. Los roles permitidos son: Admin, Supervisor, Cajero y Cobrador.");
        }

        private static bool EsRolAdministrativo(string? rol) =>
            string.Equals(rol, "Admin", StringComparison.OrdinalIgnoreCase) || string.Equals(rol, "SuperAdmin", StringComparison.OrdinalIgnoreCase);

        public async Task<MiembroEquipoDTO> CrearMiembroEquipoAsync(int empresaId, string rolCreador, CrearMiembroEquipoRequestDTO dto, CancellationToken cancellationToken = default)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));
            if (empresaId <= 0) throw new ArgumentException("No se pudo determinar la empresa del usuario.");

            var rol = NormalizarRolEquipo(dto.Rol);
            if (rol == "Admin" && !EsRolAdministrativo(rolCreador))
                throw new UnauthorizedAccessException("Sólo un Administrador puede crear otros usuarios Administradores.");

            var usuario = dto.Usuario.Trim();
            var correo = dto.Correo.Trim();

            var existeUsuario = await _context.Prestamistas.AnyAsync(p => p.Usuario == usuario, cancellationToken);
            if (existeUsuario) throw new ArgumentException("El nombre de usuario ya está en uso.");

            var existeEmail = await _context.Prestamistas.AnyAsync(p => p.Correo == correo, cancellationToken);
            if (existeEmail) throw new ArgumentException("El correo ya está registrado.");

            var nuevoUsuario = new Prestamista
            {
                Nombre = dto.Nombre.Trim(),
                Apellido = dto.Apellido.Trim(),
                Usuario = usuario,
                Correo = correo,
                ContraseniaHash = PasswordHasher.Hash(dto.Contrasenia),
                Rol = rol,
                Sucursal = string.IsNullOrWhiteSpace(dto.Sucursal) ? "Casa Central" : dto.Sucursal.Trim(),
                EmpresaId = empresaId,
                EsActivo = true,
                TasaMoraDiaria = 1.0m,
                DiasGracia = 0
            };

            _context.Prestamistas.Add(nuevoUsuario);
            await _context.SaveChangesAsync(cancellationToken);

            return new MiembroEquipoDTO
            {
                Id = nuevoUsuario.Id,
                Nombre = nuevoUsuario.Nombre,
                Apellido = nuevoUsuario.Apellido,
                Usuario = nuevoUsuario.Usuario,
                Correo = nuevoUsuario.Correo ?? "",
                Rol = nuevoUsuario.Rol,
                Sucursal = nuevoUsuario.Sucursal,
                EsActivo = nuevoUsuario.EsActivo
            };
        }

        public async Task<bool> ToggleEstadoMiembroEquipoAsync(int idMiembro, int empresaId, string rolSolicitante, CancellationToken cancellationToken = default)
        {
            var miembro = await _context.Prestamistas
                .FirstOrDefaultAsync(p => p.Id == idMiembro && (p.EmpresaId == empresaId || p.Id == empresaId), cancellationToken);

            if (miembro == null) throw new ArgumentException("Miembro de equipo no encontrado.");
            if (miembro.Id == empresaId) throw new InvalidOperationException("No se puede desactivar la cuenta principal de la empresa.");
            if (EsRolAdministrativo(miembro.Rol) && !EsRolAdministrativo(rolSolicitante))
                throw new UnauthorizedAccessException("Sólo un Administrador puede modificar el estado de otro Administrador.");

            miembro.EsActivo = !miembro.EsActivo;

            if (!miembro.EsActivo)
            {
                var sesionesActivas = await _context.RefreshTokens
                    .Where(r => r.PrestamistaId == miembro.Id && r.RevokedAt == null)
                    .ToListAsync(cancellationToken);
                foreach (var sesion in sesionesActivas)
                {
                    sesion.RevokedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        /// <summary>
        /// Mapea el prestamista y, si es un miembro del equipo, informa la suscripción
        /// del titular de la empresa (los campos de suscripción viven en esa cuenta).
        /// </summary>
        private async Task<PrestamistaResponseDTO> MapToResponseConSuscripcionAsync(Prestamista prestamista, CancellationToken cancellationToken)
        {
            var dto = MapToResponse(prestamista);
            var empresaId = prestamista.EmpresaId ?? prestamista.Id;

            Prestamista? titular = null;
            if (empresaId != prestamista.Id)
            {
                titular = await _context.Prestamistas
                    .FirstOrDefaultAsync(p => p.Id == empresaId, cancellationToken);
            }
            titular ??= prestamista;

            AplicarSuscripcion(dto, titular);
            return dto;
        }

        public async Task<PrestamistaResponseDTO?> ObtenerPerfilActualAsync(int idPrestamista, CancellationToken cancellationToken = default)
        {
            var prestamista = await ObtenerPrestamistaPorIdAsync(idPrestamista, cancellationToken);
            return prestamista == null ? null : await MapToResponseConSuscripcionAsync(prestamista, cancellationToken);
        }

        private static void AplicarSuscripcion(PrestamistaResponseDTO dto, Prestamista titular)
        {
            dto.PlanSuscripcion = titular.PlanSuscripcion ?? "Starter";
            dto.EstadoSuscripcion = titular.EstadoSuscripcion ?? "Activo";
            dto.FechaVencimientoSuscripcion = titular.FechaVencimientoSuscripcion;
            dto.DiasRestantesPrueba = CalcularDiasRestantesPrueba(titular);
        }

        private static int? CalcularDiasRestantesPrueba(Prestamista titular)
        {
            if (!string.Equals(titular.EstadoSuscripcion, "Prueba", StringComparison.OrdinalIgnoreCase)
                || !titular.FechaVencimientoSuscripcion.HasValue)
                return null;

            var restante = (int)Math.Ceiling((titular.FechaVencimientoSuscripcion.Value - DateTime.UtcNow).TotalDays);
            return Math.Max(0, restante);
        }

        private static PrestamistaResponseDTO MapToResponse(Prestamista prestamista)
        {
            return new PrestamistaResponseDTO
            {
                Id = prestamista.Id,
                Nombre = prestamista.Nombre,
                Apellido = prestamista.Apellido,
                Usuario = prestamista.Usuario,
                Correo = prestamista.Correo ?? "",
                EsActivo = prestamista.EsActivo,
                NombreFantasia = prestamista.NombreFantasia,
                Cuit = prestamista.Cuit,
                Direccion = prestamista.Direccion,
                Telefono = prestamista.Telefono,
                TasaMoraDiaria = prestamista.TasaMoraDiaria,
                DiasGracia = prestamista.DiasGracia,
                PoliticaCobranza = prestamista.PoliticaCobranza,
                Rol = prestamista.Rol ?? "Admin",
                Sucursal = prestamista.Sucursal ?? "Casa Central",
                EmpresaId = prestamista.EmpresaId ?? prestamista.Id
            };
        }
    }
}
