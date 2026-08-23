using System;
using System.Linq;
using PrestaPro.Controllers;
using PrestaPro.DTOs;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations;

public class CalculadoraService : ICalculadoraService
{
    public SimulacionPrestamoOutputDTO CalcularSimulacion(SimulacionPrestamoEntryDTO entry)
    {
        ValidarEntry(entry);

        SimulacionPrestamoOutputDTO resultado;
        switch (entry.IdSistAmortizacion)
        {
            case 1: resultado = CalcularFrances(entry); break;
            case 2: resultado = CalcularAleman(entry); break;
            case 3: resultado = CalcularAmericano(entry); break;
            case 4: resultado = CalcularDirecto(entry); break;
            default:
                resultado = CalcularFrances(entry);
                break;
        }

        resultado.TasaEfectivaAnual = CalcularTasaEfectivaAnual(entry.InteresMensual);

        return resultado;
    }

    public decimal CalcularInteresMoratorio(decimal montoCuotaOriginal, DateTime fechaVencimiento, DateTime fechaPago, decimal tasaDiaria = 1.0m, int diasGracia = 0)
    {
        if (fechaPago <= fechaVencimiento) return 0;
        var diasAtraso = (fechaPago.Date - fechaVencimiento.Date).Days;
        
        if (diasAtraso <= diasGracia) return 0;

        var diasConMora = diasAtraso - Math.Max(0, diasGracia);

        if (tasaDiaria <= 0) tasaDiaria = 1.0m;

        var interes = montoCuotaOriginal * (tasaDiaria / 100m) * diasConMora;
        return Math.Round(interes, 2, MidpointRounding.AwayFromZero);
    }

    public decimal CalcularTasaEfectivaAnual(decimal tasaMensual)
    {
        var i = (double)(tasaMensual / 100);
        var tea = Math.Pow(1 + i, 12) - 1;
        return Math.Round((decimal)tea * 100, 2);
    }

    private void ValidarEntry(SimulacionPrestamoEntryDTO entry)
    {
        if (entry.MontoPrestamo <= 0) throw new ArgumentException("El monto del préstamo debe ser mayor a cero");
        if (entry.CantidadCuotas <= 0) throw new ArgumentException("La cantidad de cuotas debe ser mayor a cero");
        if (entry.InteresMensual < 0) throw new ArgumentException("El interés no puede ser negativo");
        if (entry.FrecuenciaPago <= 0) entry.FrecuenciaPago = 1;
    }

    private static readonly Dictionary<string, HashSet<string>> FeriadosPorPais = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AR"] = new() { "01-01", "24-03", "02-04", "01-05", "25-05", "20-06", "09-07", "17-08", "12-10", "20-11", "08-12", "25-12" }, // Argentina
        ["MX"] = new() { "01-01", "05-02", "21-03", "01-05", "16-09", "20-11", "25-12" }, // México
        ["CO"] = new() { "01-01", "01-05", "20-07", "07-08", "08-12", "25-12" }, // Colombia
        ["CL"] = new() { "01-01", "01-05", "21-05", "16-07", "18-09", "19-09", "25-12" }, // Chile
        ["PE"] = new() { "01-01", "01-05", "28-07", "29-07", "08-10", "08-12", "25-12" }, // Perú
        ["ES"] = new() { "01-01", "06-01", "01-05", "15-08", "12-10", "01-11", "06-12", "08-12", "25-12" }, // España
        ["GLOBAL"] = new() { "01-01", "01-05", "25-12" }
    };

    public static bool EsFeriado(DateTime fecha, string codigoPais = "AR")
    {
        var key = fecha.ToString("dd-MM");
        if (FeriadosPorPais.TryGetValue(codigoPais, out var feriados) && feriados.Contains(key))
            return true;

        return FeriadosPorPais["AR"].Contains(key);
    }

    private static bool EsFeriadoOFeriadoPuente(DateTime fecha)
    {
        return EsFeriado(fecha, "AR");
    }

    private static DateTime AjustarDiaHabil(DateTime fecha, bool excluirDomingos, bool excluirFeriados)
    {
        var actual = fecha;
        while ((excluirDomingos && actual.DayOfWeek == DayOfWeek.Sunday) ||
               (excluirFeriados && (actual.DayOfWeek == DayOfWeek.Saturday || actual.DayOfWeek == DayOfWeek.Sunday || EsFeriadoOFeriadoPuente(actual))))
        {
            actual = actual.AddDays(1);
        }
        return actual;
    }

    private DateTime CalcularFechaVencimiento(DateTime? fechaInicio, int numeroCuota, int frecuenciaPago, bool excluirDomingos = false, bool excluirFeriados = false)
    {
        var inicio = fechaInicio ?? DateTime.Today;
        DateTime vto;

        if (frecuenciaPago == 4) // Diario
        {
            var current = inicio;
            int added = 0;
            while (added < numeroCuota)
            {
                current = current.AddDays(1);
                if (excluirFeriados)
                {
                    if (current.DayOfWeek != DayOfWeek.Saturday && current.DayOfWeek != DayOfWeek.Sunday && !EsFeriadoOFeriadoPuente(current))
                    {
                        added++;
                    }
                }
                else if (excluirDomingos)
                {
                    if (current.DayOfWeek != DayOfWeek.Sunday)
                    {
                        added++;
                    }
                }
                else
                {
                    added++;
                }
            }
            vto = current;
        }
        else
        {
            vto = frecuenciaPago switch
            {
                2 => inicio.AddDays(15 * numeroCuota), // Quincenal
                3 => inicio.AddDays(7 * numeroCuota),  // Semanal
                _ => inicio.AddMonths(numeroCuota)     // Mensual (1)
            };

            vto = AjustarDiaHabil(vto, excluirDomingos, excluirFeriados);
        }

        return vto;
    }

    private decimal ObtenerTasaPeriodica(decimal interesMensual, int frecuenciaPago)
    {
        return frecuenciaPago switch
        {
            2 => Math.Round(interesMensual / 2m, 4),  // Quincenal
            3 => Math.Round(interesMensual / 4m, 4),  // Semanal
            4 => Math.Round(interesMensual / 30m, 4), // Diario
            _ => interesMensual                      // Mensual (1)
        };
    }

    private SimulacionPrestamoOutputDTO CalcularDirecto(SimulacionPrestamoEntryDTO entry)
    {
        var tasaPeriodica = ObtenerTasaPeriodica(entry.InteresMensual, entry.FrecuenciaPago);
        var interesTotal = entry.MontoPrestamo * (tasaPeriodica / 100m) * entry.CantidadCuotas;
        var totalAPagar = entry.MontoPrestamo + interesTotal;
        var montoCuota = Math.Round(totalAPagar / entry.CantidadCuotas, 2, MidpointRounding.AwayFromZero);
        totalAPagar = montoCuota * entry.CantidadCuotas;

        var resultado = new SimulacionPrestamoOutputDTO
        {
            MontoCuota = montoCuota,
            TotalAPagar = totalAPagar
        };

        var capitalPorCuota = entry.MontoPrestamo / entry.CantidadCuotas;
        var interesPorCuota = entry.MontoPrestamo * (tasaPeriodica / 100m);
        var saldoRestante = entry.MontoPrestamo;

        for (int i = 1; i <= entry.CantidadCuotas; i++)
        {
            decimal capitalRound = (i == entry.CantidadCuotas)
                ? Math.Round(saldoRestante, 2, MidpointRounding.AwayFromZero)
                : Math.Round(capitalPorCuota, 2, MidpointRounding.AwayFromZero);

            saldoRestante -= capitalRound;

            resultado.DetalleCuotas.Add(new CuotaSimuladaDTO
            {
                NumeroCuota = i,
                Monto = montoCuota,
                Capital = capitalRound,
                Interes = Math.Round(interesPorCuota, 2, MidpointRounding.AwayFromZero),
                SaldoRestante = saldoRestante > 0 ? Math.Round(saldoRestante, 2, MidpointRounding.AwayFromZero) : 0,
                FechaVencimiento = CalcularFechaVencimiento(entry.FechaInicio, i, entry.FrecuenciaPago, entry.ExcluirDomingos, entry.ExcluirFeriados)
            });
        }
        return resultado;
    }

    private SimulacionPrestamoOutputDTO CalcularFrances(SimulacionPrestamoEntryDTO entry)
    {
        var tasaPeriodica = ObtenerTasaPeriodica(entry.InteresMensual, entry.FrecuenciaPago);
        var i = (double)(tasaPeriodica / 100m);
        var n = entry.CantidadCuotas;
        var P = (double)entry.MontoPrestamo;

        decimal cuota;
        if (i == 0)
        {
            cuota = Math.Round(entry.MontoPrestamo / n, 2, MidpointRounding.AwayFromZero);
        }
        else
        {
            var factor = Math.Pow(1 + i, n);
            var cuotaDouble = P * (i * factor) / (factor - 1);
            cuota = Math.Round((decimal)cuotaDouble, 2, MidpointRounding.AwayFromZero);
        }

        var resultado = new SimulacionPrestamoOutputDTO
        {
            MontoCuota = cuota,
            TotalAPagar = Math.Round(cuota * n, 2, MidpointRounding.AwayFromZero)
        };

        var saldo = entry.MontoPrestamo;
        for (int k = 1; k <= n; k++)
        {
            var interes = Math.Round(saldo * (tasaPeriodica / 100m), 2, MidpointRounding.AwayFromZero);
            var capital = cuota - interes;

            if (k == n)
            {
                capital = saldo;
                cuota = capital + interes;
            }

            saldo -= capital;

            resultado.DetalleCuotas.Add(new CuotaSimuladaDTO
            {
                NumeroCuota = k,
                Monto = Math.Round(cuota, 2, MidpointRounding.AwayFromZero),
                Capital = Math.Round(capital, 2, MidpointRounding.AwayFromZero),
                Interes = Math.Round(interes, 2, MidpointRounding.AwayFromZero),
                SaldoRestante = saldo > 0 ? Math.Round(saldo, 2, MidpointRounding.AwayFromZero) : 0,
                FechaVencimiento = CalcularFechaVencimiento(entry.FechaInicio, k, entry.FrecuenciaPago, entry.ExcluirDomingos, entry.ExcluirFeriados)
            });
        }

        resultado.TotalAPagar = Math.Round(resultado.DetalleCuotas.Sum(c => c.Monto), 2, MidpointRounding.AwayFromZero);
        return resultado;
    }

    private SimulacionPrestamoOutputDTO CalcularAleman(SimulacionPrestamoEntryDTO entry)
    {
        var tasaPeriodica = ObtenerTasaPeriodica(entry.InteresMensual, entry.FrecuenciaPago);
        var n = entry.CantidadCuotas;
        var amortizacionConstante = Math.Round(entry.MontoPrestamo / n, 2, MidpointRounding.AwayFromZero);
        var saldo = entry.MontoPrestamo;

        var resultado = new SimulacionPrestamoOutputDTO
        {
            MontoCuota = 0,
            TotalAPagar = 0
        };

        for (int k = 1; k <= n; k++)
        {
            var interes = Math.Round(saldo * (tasaPeriodica / 100m), 2, MidpointRounding.AwayFromZero);
            var capital = amortizacionConstante;

            if (k == n)
            {
                capital = saldo;
            }

            var cuota = capital + interes;
            saldo -= capital;
            resultado.TotalAPagar += cuota;

            resultado.DetalleCuotas.Add(new CuotaSimuladaDTO
            {
                NumeroCuota = k,
                Monto = Math.Round(cuota, 2, MidpointRounding.AwayFromZero),
                Capital = Math.Round(capital, 2, MidpointRounding.AwayFromZero),
                Interes = Math.Round(interes, 2, MidpointRounding.AwayFromZero),
                SaldoRestante = saldo > 0 ? Math.Round(saldo, 2, MidpointRounding.AwayFromZero) : 0,
                FechaVencimiento = CalcularFechaVencimiento(entry.FechaInicio, k, entry.FrecuenciaPago, entry.ExcluirDomingos, entry.ExcluirFeriados)
            });
        }

        resultado.TotalAPagar = Math.Round(resultado.TotalAPagar, 2, MidpointRounding.AwayFromZero);
        resultado.MontoCuota = resultado.DetalleCuotas.First().Monto;
        return resultado;
    }

    private SimulacionPrestamoOutputDTO CalcularAmericano(SimulacionPrestamoEntryDTO entry)
    {
        var tasaPeriodica = ObtenerTasaPeriodica(entry.InteresMensual, entry.FrecuenciaPago);
        var n = entry.CantidadCuotas;
        var interesConstante = Math.Round(entry.MontoPrestamo * (tasaPeriodica / 100m), 2, MidpointRounding.AwayFromZero);
        var saldo = entry.MontoPrestamo;

        var resultado = new SimulacionPrestamoOutputDTO
        {
            MontoCuota = interesConstante,
            TotalAPagar = 0
        };

        for (int k = 1; k <= n; k++)
        {
            var interes = interesConstante;
            decimal capital = 0;
            decimal cuota = interes;

            if (k == n)
            {
                capital = entry.MontoPrestamo;
                cuota = capital + interes;
            }

            saldo -= capital;
            resultado.TotalAPagar += cuota;

            resultado.DetalleCuotas.Add(new CuotaSimuladaDTO
            {
                NumeroCuota = k,
                Monto = Math.Round(cuota, 2, MidpointRounding.AwayFromZero),
                Capital = Math.Round(capital, 2, MidpointRounding.AwayFromZero),
                Interes = Math.Round(interes, 2, MidpointRounding.AwayFromZero),
                SaldoRestante = saldo > 0 ? Math.Round(saldo, 2, MidpointRounding.AwayFromZero) : 0,
                FechaVencimiento = CalcularFechaVencimiento(entry.FechaInicio, k, entry.FrecuenciaPago, entry.ExcluirDomingos, entry.ExcluirFeriados)
            });
        }

        resultado.TotalAPagar = Math.Round(resultado.TotalAPagar, 2, MidpointRounding.AwayFromZero);
        return resultado;
    }
}
