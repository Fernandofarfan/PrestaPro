#nullable enable
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Controllers;

[Route("api/lenders")]
[ApiController]
public class PrestamistaController : ControllerBase
{
    private readonly IPrestamistaService _service;
    private readonly JwtTokenGenerator _jwt;
    private readonly ICurrentUserService _currentUser;

    public PrestamistaController(IPrestamistaService service, JwtTokenGenerator jwt, ICurrentUserService currentUser)
    {
        _service = service;
        _jwt = jwt;
        _currentUser = currentUser;
    }

    [AllowAnonymous]
    [EnableRateLimiting("public")]
    [HttpPost("register")]
    public async Task<ActionResult> Registrar([FromBody] PrestamistaRegisterDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var id = await _service.RegistrarPrestamistaAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(ObtenerActual), new { id }, null);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<PrestamistaResponseDTO>> ObtenerActual(CancellationToken cancellationToken = default)
    {
        var prestamistaIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (prestamistaIdClaim == null || !int.TryParse(prestamistaIdClaim.Value, out var prestamistaId))
            return Unauthorized(new { message = "Token inválido o expirado." });

        var prestamista = await _service.ObtenerPrestamistaPorIdAsync(prestamistaId, cancellationToken);
        if (prestamista == null)
            return NotFound(new { message = "Prestamista no encontrado." });

        return Ok(MapToResponse(prestamista));
    }

    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDTO>> Login([FromBody] PrestamistaLoginDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var authResult = await _service.LoginConTokensAsync(dto.Usuario, dto.Contrasenia, cancellationToken);
            if (authResult == null)
                return Unauthorized(new { message = "Credenciales incorrectas o usuario desactivado." });

            return Ok(authResult);
        }
        catch (InvalidOperationException ex)
        {
            // Cuenta bloqueada temporalmente por exceso de intentos fallidos
            return StatusCode(StatusCodes.Status429TooManyRequests, new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("refresh-token")]
    public async Task<ActionResult<AuthResponseDTO>> RefreshToken([FromBody] RefreshTokenRequestDTO dto, CancellationToken cancellationToken = default)
    {
        var result = await _service.RefreshTokenAsync(dto.RefreshToken, cancellationToken);
        if (result == null)
            return Unauthorized(new { message = "Refresh token inválido, expirado o revocado." });

        return Ok(result);
    }

    [Authorize]
    [HttpPost("revoke-token")]
    public async Task<ActionResult> RevokeToken([FromBody] RevokeTokenRequestDTO dto, CancellationToken cancellationToken = default)
    {
        var result = await _service.RevokeTokenAsync(dto.Token, _currentUser.PrestamistaId, cancellationToken);
        if (result) return Ok(new { message = "Sesión revocada exitosamente." });
        return BadRequest(new { message = "No se pudo revocar el token indicado." });
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult> ActualizarPerfil([FromBody] PrestamistaUpdateDTO dto, CancellationToken cancellationToken = default)
    {
        var prestamistaIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (prestamistaIdClaim == null || !int.TryParse(prestamistaIdClaim.Value, out var id))
            return Unauthorized(new { message = "Token inválido o expirado." });

        try
        {
            var resultado = await _service.UpdatePerfilAsync(id, dto, cancellationToken);
            if (resultado) return Ok(new { message = "Perfil actualizado correctamente." });
            return BadRequest(new { message = "No se pudo actualizar el perfil." });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpGet("team")]
    public async Task<ActionResult<List<MiembroEquipoDTO>>> ObtenerEquipo(CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAdmin && !_currentUser.IsSupervisor)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Sólo administradores y supervisores pueden ver el equipo." });

        var equipo = await _service.ObtenerEquipoAsync(_currentUser.EmpresaId, cancellationToken);
        return Ok(equipo);
    }

    [Authorize]
    [HttpPost("team")]
    public async Task<ActionResult<MiembroEquipoDTO>> CrearMiembroEquipo([FromBody] CrearMiembroEquipoRequestDTO dto, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAdmin && !_currentUser.IsSupervisor)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Sólo administradores y supervisores pueden crear usuarios." });

        try
        {
            var miembro = await _service.CrearMiembroEquipoAsync(_currentUser.EmpresaId, _currentUser.Rol, dto, cancellationToken);
            return Ok(miembro);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPatch("team/{id:int}/toggle-status")]
    public async Task<ActionResult> ToggleEstadoMiembro(int id, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAdmin && !_currentUser.IsSupervisor)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Sólo administradores y supervisores pueden modificar usuarios." });

        try
        {
            await _service.ToggleEstadoMiembroEquipoAsync(id, _currentUser.EmpresaId, _currentUser.Rol, cancellationToken);
            return Ok(new { message = "Estado actualizado correctamente." });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [EnableRateLimiting("public")]
    [HttpPost("recuperar-password")]
    public async Task<ActionResult> RecuperarPassword([FromBody] RecuperarPasswordRequestDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            await _service.GenerarTokenRecuperacionAsync(dto.CorreoOUsuario, cancellationToken);
            return Ok(new { message = "Si la cuenta existe, se han enviado las instrucciones de recuperación al correo registrado." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [EnableRateLimiting("public")]
    [HttpPost("reset-password")]
    public async Task<ActionResult> ResetPassword([FromBody] ResetPasswordRequestDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _service.ResetearPasswordAsync(dto.Token, dto.NuevaContrasenia, cancellationToken);
            if (resultado)
                return Ok(new { message = "Contraseña restablecida exitosamente. Ya puedes iniciar sesión." });
            return BadRequest(new { message = "No se pudo restablecer la contraseña." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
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
