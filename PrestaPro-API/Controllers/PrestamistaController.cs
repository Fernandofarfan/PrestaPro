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
    [HttpPost("register")]
    public async Task<ActionResult> Registrar([FromBody] PrestamistaRegisterDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var id = await _service.RegistrarPrestamistaAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(ObtenerActual), new { id }, null);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<PrestamistaResponseDTO>> ObtenerActual(CancellationToken cancellationToken = default)
    {
        try
        {
            var prestamistaIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (prestamistaIdClaim == null)
                return Unauthorized(new { message = "Token inválido o expirado." });

            int prestamistaId = int.Parse(prestamistaIdClaim.Value);

            var prestamista = await _service.ObtenerPrestamistaPorIdAsync(prestamistaId, cancellationToken);
            if (prestamista == null)
                return NotFound(new { message = "Prestamista no encontrado." });

            var response = MapToResponse(prestamista);
            return Ok(response);
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Ocurrió un error interno al obtener el prestamista." });
        }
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
        catch (Exception)
        {
            return StatusCode(500, new { message = "Ocurrió un error interno durante el inicio de sesión." });
        }
    }

    [AllowAnonymous]
    [HttpPost("refresh-token")]
    public async Task<ActionResult<AuthResponseDTO>> RefreshToken([FromBody] RefreshTokenRequestDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _service.RefreshTokenAsync(dto.RefreshToken, cancellationToken);
            if (result == null)
                return Unauthorized(new { message = "Refresh token inválido, expirado o revocado." });

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPost("revoke-token")]
    public async Task<ActionResult> RevokeToken([FromBody] RevokeTokenRequestDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _service.RevokeTokenAsync(dto.Token, cancellationToken);
            if (result) return Ok(new { message = "Sesión revocada exitosamente." });
            return BadRequest(new { message = "No se pudo revocar el token indicado." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult> ActualizarPerfil([FromBody] PrestamistaUpdateDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var prestamistaIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (prestamistaIdClaim == null)
                return Unauthorized(new { message = "Token inválido o expirado." });

            int id = int.Parse(prestamistaIdClaim.Value);
            
            var resultado = await _service.UpdatePerfilAsync(id, dto, cancellationToken);
            if (resultado) return Ok(new { message = "Perfil actualizado correctamente." });
            return BadRequest(new { message = "No se pudo actualizar el perfil." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpGet("team")]
    public async Task<ActionResult<List<MiembroEquipoDTO>>> ObtenerEquipo(CancellationToken cancellationToken = default)
    {
        try
        {
            var empresaId = _currentUser.EmpresaId;
            var equipo = await _service.ObtenerEquipoAsync(empresaId, cancellationToken);
            return Ok(equipo);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPost("team")]
    public async Task<ActionResult<MiembroEquipoDTO>> CrearMiembroEquipo([FromBody] CrearMiembroEquipoRequestDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!_currentUser.IsAdmin && !_currentUser.IsSupervisor)
                return Forbid();

            var empresaId = _currentUser.EmpresaId;
            var miembro = await _service.CrearMiembroEquipoAsync(empresaId, dto, cancellationToken);
            return Ok(miembro);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPatch("team/{id:int}/toggle-status")]
    public async Task<ActionResult> ToggleEstadoMiembro(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!_currentUser.IsAdmin && !_currentUser.IsSupervisor)
                return Forbid();

            var empresaId = _currentUser.EmpresaId;
            var ok = await _service.ToggleEstadoMiembroEquipoAsync(id, empresaId, cancellationToken);
            return Ok(new { message = "Estado actualizado correctamente." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("recuperar-password")]
    public async Task<ActionResult> RecuperarPassword([FromBody] RecuperarPasswordRequestDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            await _service.GenerarTokenRecuperacionAsync(dto.CorreoOUsuario, cancellationToken);
            return Ok(new { message = "Si la cuenta existe, se han enviado las instrucciones de recuperación al correo registrado." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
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
        catch (Exception ex)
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
