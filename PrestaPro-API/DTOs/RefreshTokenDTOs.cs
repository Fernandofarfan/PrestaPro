#nullable enable
using System.ComponentModel.DataAnnotations;

namespace PrestaPro.DTOs;

public class RefreshTokenRequestDTO
{
    [Required(ErrorMessage = "El refresh token es obligatorio")]
    public string RefreshToken { get; set; } = string.Empty;
}

public class RevokeTokenRequestDTO
{
    [Required(ErrorMessage = "El token a revocar es obligatorio")]
    public string Token { get; set; } = string.Empty;
}

public class AuthResponseDTO
{
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public PrestamistaResponseDTO Prestamista { get; set; } = new();
}

public class MiembroEquipoDTO
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Rol { get; set; } = "Cobrador";
    public string? Sucursal { get; set; }
    public bool EsActivo { get; set; } = true;
}

public class CrearMiembroEquipoRequestDTO
{
    [Required(ErrorMessage = "El nombre es obligatorio")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio")]
    public string Apellido { get; set; } = string.Empty;

    [Required(ErrorMessage = "El usuario es obligatorio")]
    public string Usuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "Formato de correo inválido")]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria")]
    [StringLength(64, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 64 caracteres")]
    [RegularExpression(@"^(?=.*[0-9]).*$", ErrorMessage = "La contraseña debe contener al menos un número")]
    public string Contrasenia { get; set; } = string.Empty;

    [Required(ErrorMessage = "El rol es obligatorio")]
    public string Rol { get; set; } = "Cobrador"; // "Supervisor", "Cajero", "Cobrador"

    public string? Sucursal { get; set; } = "Casa Central";
}
