#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PrestaPro.DTOs;
using PrestaPro.Models;

namespace PrestaPro.Services.Interfaces;

public interface IPrestamistaService
{
    Task<Prestamista?> LoginAsync(string email, string contrasenia, CancellationToken cancellationToken = default);
    Task<AuthResponseDTO?> LoginConTokensAsync(string email, string contrasenia, CancellationToken cancellationToken = default);
    Task<AuthResponseDTO?> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task<bool> RevokeTokenAsync(string token, int prestamistaId, CancellationToken cancellationToken = default);
    Task<Prestamista?> ObtenerPrestamistaPorEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<Prestamista?> ObtenerPrestamistaPorIdAsync(int idPrestamista, CancellationToken cancellationToken = default);
    Task<int> RegistrarPrestamistaAsync(PrestamistaRegisterDto dto, CancellationToken cancellationToken = default);
    Task<int> ObtenerIdUsuarioLogueado(CancellationToken cancellationToken = default);
    Task<bool> UpdatePerfilAsync(int id, PrestamistaUpdateDTO dto, CancellationToken cancellationToken = default);
    Task<PrestamistaResponseDTO?> ObtenerPerfilActualAsync(int idPrestamista, CancellationToken cancellationToken = default);
    Task GenerarTokenRecuperacionAsync(string correoOUsuario, CancellationToken cancellationToken = default);
    Task<bool> ResetearPasswordAsync(string token, string nuevaContrasenia, CancellationToken cancellationToken = default);
    Task<List<MiembroEquipoDTO>> ObtenerEquipoAsync(int empresaId, CancellationToken cancellationToken = default);
    Task<MiembroEquipoDTO> CrearMiembroEquipoAsync(int empresaId, string rolCreador, CrearMiembroEquipoRequestDTO dto, CancellationToken cancellationToken = default);
    Task<bool> ToggleEstadoMiembroEquipoAsync(int idMiembro, int empresaId, string rolSolicitante, CancellationToken cancellationToken = default);
}
