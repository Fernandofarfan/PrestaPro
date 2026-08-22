using System.ComponentModel.DataAnnotations;

namespace TuCredito.DTOs;
    public class PrestamistaLoginDTO
    {
        [Required(ErrorMessage = "El usuario es obligatorio")]
        public string Usuario { get; set; } = string.Empty;
        [Required(ErrorMessage = "La contraseña es obligatoria")]
        public string Contrasenia { get; set; } = string.Empty;  
    }
