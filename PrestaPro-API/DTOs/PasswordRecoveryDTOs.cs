using System.ComponentModel.DataAnnotations;

namespace PrestaPro.DTOs;

public class RecuperarPasswordRequestDTO
{
    [Required(ErrorMessage = "El correo o usuario es obligatorio")]
    public string CorreoOUsuario { get; set; } = string.Empty;
}

public class ResetPasswordRequestDTO
{
    [Required(ErrorMessage = "El token de recuperación es obligatorio")]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria")]
    [StringLength(32, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 32 caracteres")]
    [RegularExpression(@"^(?=.*[0-9]).*$", ErrorMessage = "La contraseña debe contener al menos un número")]
    public string NuevaContrasenia { get; set; } = string.Empty;
}
