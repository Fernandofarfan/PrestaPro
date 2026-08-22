using System.Collections.Generic;

namespace TuCredito.DTOs
{
    public class CreditScoringDTO
    {
        public int Dni { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public int Score { get; set; } // 0 - 1000
        public string Categoria { get; set; } = "B"; // A+, A, B, C, D
        public string NivelRiesgo { get; set; } = "Medio"; // Bajo, Moderado, Alto, Crítico
        public decimal PorcentajePuntualidad { get; set; }
        public int TotalPrestamosHistoricos { get; set; }
        public int PrestamosCanceladosExitosamente { get; set; }
        public int CuotasVencidasActualmente { get; set; }
        public decimal MontoMaximoSugerido { get; set; }
        public int? BcraSituacion { get; set; }
        public string? BcraDenominacion { get; set; }
        public List<string> FactoresPositivos { get; set; } = new();
        public List<string> FactoresNegativos { get; set; } = new();
        public string Recomendacion { get; set; } = string.Empty;
    }
}
