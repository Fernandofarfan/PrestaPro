using System.ComponentModel.DataAnnotations;

namespace PrestaPro.Controllers;
    public class SimulacionPrestamoEntryDTO
    {
        [Required(ErrorMessage = "El Monto del Préstamo es obligatorio")]
        [Range(0.01, double.MaxValue, ErrorMessage = "El Monto del Préstamo debe ser mayor a 0")]
        public decimal MontoPrestamo { get; set; }  

        [Required(ErrorMessage = "La Cantidad de Cuotas es obligatoria")]
        [Range(1, 120, ErrorMessage = "La Cantidad de Cuotas debe estar entre 1 y 120")]
        public int CantidadCuotas { get; set; }

        [Required(ErrorMessage = "El Interés Mensual es obligatorio")]
        [Range(0, 100, ErrorMessage = "El Interés Mensual debe ser un valor positivo")]
        public decimal InteresMensual { get; set; }  

        public DateTime? FechaInicio { get; set; }    
        public int? RedondeoMultiplo { get; set; }
        
        public int IdSistAmortizacion { get; set; } = 1; 

        public int FrecuenciaPago { get; set; } = 1; // 1 = Mensual, 2 = Quincenal, 3 = Semanal, 4 = Diario

        public string Moneda { get; set; } = "ARS";

        public bool ExcluirDomingos { get; set; } = false;
        public bool ExcluirFeriados { get; set; } = true;
        public decimal GastosAdministrativos { get; set; } = 0m;
        public decimal SeguroVida { get; set; } = 0m;
    }
