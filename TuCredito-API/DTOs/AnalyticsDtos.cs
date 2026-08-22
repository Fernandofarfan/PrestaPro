using System;
using System.Collections.Generic;

namespace TuCredito.DTOs;

public class CashflowForecastDto
{
    public decimal TotalCobranzasProyectadas30Dias { get; set; }
    public decimal TotalCobranzasProyectadas60Dias { get; set; }
    public decimal TotalCobranzasProyectadas90Dias { get; set; }
    public decimal TotalCobranzasProyectadas180Dias { get; set; }
    public decimal SaldoCajaDisponibleActual { get; set; }
    public List<CashflowPeriodDto> Periodos { get; set; } = new();
}

public class CashflowPeriodDto
{
    public string Periodo { get; set; } = string.Empty; // e.g. "Semana 1", "Marzo 2026"
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public decimal CobranzaEsperada { get; set; }
    public decimal CobranzaPonderadaRiesgo { get; set; }
    public decimal EgresosEstimados { get; set; }
    public decimal FlujoNetoProyectado => CobranzaPonderadaRiesgo - EgresosEstimados;
    public int CantidadCuotasAVencer { get; set; }
}

public class VintageCohortDto
{
    public string MesOrigen { get; set; } = string.Empty; // e.g. "2025-11"
    public decimal CapitalColocado { get; set; }
    public int CantidadCreditos { get; set; }
    public decimal MoraM1Percent { get; set; } // % Mora a 30 días
    public decimal MoraM2Percent { get; set; } // % Mora a 60 días
    public decimal MoraM3Percent { get; set; } // % Mora a 90 días
    public decimal RecuperoPercent { get; set; } // % Cobrado a la fecha
    public string EstadoCosecha { get; set; } = "Madura"; // "En Curso", "Madura", "Cerrada"
}

public class VintageAnalysisDto
{
    public List<VintageCohortDto> Cosechas { get; set; } = new();
    public decimal MoraPromedio30Dias { get; set; }
    public decimal MoraPromedio60Dias { get; set; }
    public decimal MoraPromedio90Dias { get; set; }
}

public class PortfolioPerformanceDto
{
    public decimal TirAnualizadaPonderada { get; set; }
    public decimal RendimientoEfectivoMensual { get; set; }
    public decimal CapitalColocadoTotal { get; set; }
    public decimal CapitalPendienteRecupero { get; set; }
    public decimal InteresesTotalesPercibidos { get; set; }
    public decimal NplRatio { get; set; } // Non-performing loans (+90 días de atraso) %
    public decimal Par30 { get; set; } // Portfolio at Risk > 30 días %
    public decimal Par60 { get; set; } // Portfolio at Risk > 60 días %
    public decimal Par90 { get; set; } // Portfolio at Risk > 90 días %
    public int TotalCreditosActivos { get; set; }
    public int TotalPrestatariosActivos { get; set; }
}
