using System.Collections.Generic;

namespace PrestaPro.DTOs.Dashboard;

public class TramoMoraDTO
{
    public string Rango { get; set; } = string.Empty; // "Al Día", "1-30 Días", "31-60 Días", "61-90 Días", "+90 Días"
    public decimal MontoTotal { get; set; }
    public int CantidadCuotas { get; set; }
    public int CantidadPrestatarios { get; set; }
    public decimal PorcentajeDelTotal { get; set; }
}

public class AgingMoraDTO
{
    public decimal TotalCarteraVigente { get; set; }
    public decimal TotalCarteraEnMora { get; set; }
    public List<TramoMoraDTO> Tramos { get; set; } = new();
}
