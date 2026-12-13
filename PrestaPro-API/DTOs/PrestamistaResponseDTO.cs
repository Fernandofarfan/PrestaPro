namespace PrestaPro.DTOs;

public class PrestamistaResponseDTO
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public bool EsActivo { get; set; }

    public string? NombreFantasia { get; set; }
    public string? Cuit { get; set; }
    public string? Direccion { get; set; }
    public string? Telefono { get; set; }
    public decimal TasaMoraDiaria { get; set; } = 1.0m;
    public int DiasGracia { get; set; } = 0;
    public string? PoliticaCobranza { get; set; }
    public string Rol { get; set; } = "Admin";
    public string? Sucursal { get; set; }
    public int? EmpresaId { get; set; }

    // Suscripción SaaS (se informan los datos del titular de la empresa)
    public string PlanSuscripcion { get; set; } = "Starter";
    public string EstadoSuscripcion { get; set; } = "Activo";
    public DateTime? FechaVencimientoSuscripcion { get; set; }
    public int? DiasRestantesPrueba { get; set; }
}
