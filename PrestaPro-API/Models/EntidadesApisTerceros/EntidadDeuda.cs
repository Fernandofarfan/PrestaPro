using PrestaPro.Models.Enums;

namespace PrestaPro.Models.EntidadesApisTerceros;
    public class EntidadDeuda
    {
        public string? Entidad { get; set; }
        public SituacionCrediticia Situacion { get; set; }
        public decimal Monto { get; set; }
        public int DiasAtraso { get; set; }
    }
