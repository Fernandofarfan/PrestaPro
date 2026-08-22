namespace TuCredito.DTOs;
    public class EvaluacionCrediticiaResponseDTO
    {
        public  string Estado { get; set; } = string.Empty;
        public  string Motivo { get; set; } = string.Empty;
        public decimal? MontoMaximoSugerido { get; set; }
        public  string SituacionBcra { get; set; } = string.Empty;
        public  string DetalleRiesgo { get; set; } = string.Empty;
    }
