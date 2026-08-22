using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TuCredito.DTOs;
using TuCredito.Models;
using TuCredito.Security;
using TuCredito.Services.Interfaces;

namespace TuCredito.Controllers;

[Route("api/lenders")]
[ApiController]
public class PrestamistaController : ControllerBase
{
    private readonly IPrestamistaService _service;
    private readonly JwtTokenGenerator _jwt;

    public PrestamistaController(IPrestamistaService service, JwtTokenGenerator jwt)
    {
        _service = service;
        _jwt = jwt;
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
    public async Task<ActionResult> Login([FromBody] PrestamistaLoginDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var prestamista = await _service.LoginAsync(dto.Usuario, dto.Contrasenia, cancellationToken);
            if (prestamista == null)
                return Unauthorized(new { message = "Credenciales incorrectas." });

            var token = _jwt.GenerateToken(prestamista.Id, prestamista.Usuario);
            var response = MapToResponse(prestamista);

            return Ok(new
            {
                token,
                prestamista = response
            });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Ocurrió un error interno durante el inicio de sesión." });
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

    [AllowAnonymous]
    [HttpPost("recuperar-password")]
    public async Task<ActionResult> RecuperarPassword([FromBody] RecuperarPasswordRequestDTO dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var tokenOrMsg = await _service.GenerarTokenRecuperacionAsync(dto.CorreoOUsuario, cancellationToken);
            return Ok(new { message = "Instrucciones enviadas. Si la cuenta existe, se ha generado el código de recuperación.", token = tokenOrMsg });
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
            Correo = prestamista.Correo,
            EsActivo = prestamista.EsActivo,
            NombreFantasia = prestamista.NombreFantasia,
            Cuit = prestamista.Cuit,
            Direccion = prestamista.Direccion,
            Telefono = prestamista.Telefono,
            TasaMoraDiaria = prestamista.TasaMoraDiaria,
            DiasGracia = prestamista.DiasGracia,
            PoliticaCobranza = prestamista.PoliticaCobranza
        };
    }
}
