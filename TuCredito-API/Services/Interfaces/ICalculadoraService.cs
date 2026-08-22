using TuCredito.Controllers;

namespace TuCredito.Services.Interfaces;
    public interface ICalculadoraService
    {
        SimulacionPrestamoOutputDTO CalcularSimulacion(SimulacionPrestamoEntryDTO entry);
        decimal CalcularInteresMoratorio(decimal montoCuotaOriginal, DateTime fechaVencimiento, DateTime fechaPago, decimal tasaDiaria = 1.0m, int diasGracia = 0);
        decimal CalcularTasaEfectivaAnual(decimal tasaMensual);
    }
