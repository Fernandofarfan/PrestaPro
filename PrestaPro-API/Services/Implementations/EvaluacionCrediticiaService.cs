using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Models.Enums;
using PrestaPro.Services.Interfaces;
using PrestaPro.Services.Interfaces.Clients;

namespace PrestaPro.Services.Implementations
{
    public class EvaluacionCrediticiaService : IEvaluacionCrediticiaService
    {
        private readonly IBcraDeudoresService _bcraService;
        private readonly PrestaProContext _context;

        public EvaluacionCrediticiaService(IBcraDeudoresService bcraService, PrestaProContext context)
        {
            _bcraService = bcraService;
            _context = context;
        }

        public async Task<EvaluacionCrediticiaResponseDTO> EvaluarRiesgoAsync(EvaluacionCrediticiaRequestDTO request, CancellationToken cancellationToken = default)
        {
            int maxSituacion = 1;
            bool errorBcra = false;
            try 
            {
                var deudaResponse = await _bcraService.GetDeudasByCuitAsync(request.Cuit, cancellationToken);
                if (deudaResponse != null && deudaResponse.Deudas != null && deudaResponse.Deudas.Any())
                {
                    maxSituacion = deudaResponse.Deudas.Max(d => (int)d.Situacion);
                }
            }
            catch 
            {
                maxSituacion = 2; 
                errorBcra = true;
            }

            bool capacidadPagoComprometida = false;
            if (request.IngresoMensual.HasValue && request.IngresoMensual.Value > 0)
            {
                var relacionCuotaIngreso = (request.CuotaEstimada / request.IngresoMensual.Value) * 100;
                if (relacionCuotaIngreso > 30)
                {
                    capacidadPagoComprometida = true;
                }
            }

            var response = new EvaluacionCrediticiaResponseDTO
            {
                SituacionBcra = errorBcra ? "Desconocida (Error BCRA)" : $"Situación {maxSituacion}"
            };

            if (errorBcra)
            {
                response.Estado = "REVISION";
                response.Motivo = "No se pudo verificar historial crediticio (API BCRA no disponible).";
                response.DetalleRiesgo = "Requiere validación manual de antecedentes.";
            }
            else if (maxSituacion == 1)
            {
                if (capacidadPagoComprometida)
                {
                    response.Estado = "RECHAZADO"; 
                    response.Motivo = "La cuota supera el 30% de los ingresos declarados.";
                    response.DetalleRiesgo = "Voluntad de pago ALTA, Capacidad de pago BAJA.";
                    
                    if (request.IngresoMensual.HasValue)
                    {
                         var cuotaObjetivo = request.IngresoMensual.Value * 0.30m;
                         
                         if (request.CuotaEstimada > 0)
                         {
                            response.MontoMaximoSugerido = Math.Round((request.MontoSolicitado * cuotaObjetivo) / request.CuotaEstimada, 2);
                         }
                    }
                }
                else
                {
                    response.Estado = "APROBADO";
                    response.Motivo = "Cumple con todos los requisitos de riesgo.";
                    response.DetalleRiesgo = "Riesgo Bajo.";
                }
            }
            else if (maxSituacion == 2)
            {
                if (capacidadPagoComprometida)
                {
                    response.Estado = "RECHAZADO";
                    response.Motivo = "Historial irregular y capacidad de pago insuficiente.";
                    response.DetalleRiesgo = "Riesgo Alto.";
                }
                else
                {
                    if (!request.IngresoMensual.HasValue)
                    {
                        response.Estado = "RECHAZADO";
                        response.Motivo = "Historial irregular y falta de comprobación de ingresos.";
                        response.DetalleRiesgo = "Riesgo Medio-Alto (Sin Info Ingresos).";
                    }
                    else
                    {
                        response.Estado = "REVISION";
                        response.Motivo = "Requiere revisión manual por historial reciente.";
                        response.DetalleRiesgo = "Riesgo Medio.";
                    }
                }
            }
            else // Situación 3, 4, 5, 6 -> Rechazo Directo
            {
                response.Estado = "RECHAZADO";
                response.Motivo = "Situación crediticia en BCRA no apta.";
                response.DetalleRiesgo = $"Alto Riesgo de Insolvencia (Situación {maxSituacion}).";
            }

            return response;
        }

        public async Task<CreditScoringDTO> CalcularScoringAsync(int dni, CancellationToken cancellationToken = default)
        {
            if (dni <= 0) throw new ArgumentException("DNI inválido.");

            var prestatario = await _context.Prestatarios
                .Include(p => p.Prestamos)
                    .ThenInclude(pr => pr.Cuota)
                        .ThenInclude(c => c.Pagos)
                .FirstOrDefaultAsync(p => p.Dni == dni, cancellationToken);

            if (prestatario == null)
            {
                throw new ArgumentException("Prestatario no encontrado.");
            }

            var prestamos = prestatario.Prestamos.Where(p => p.IdEstado != 3).ToList();
            var totalPrestamos = prestamos.Count;
            var prestamosFinalizados = prestamos.Count(p => p.IdEstado == 2);

            var todasLasCuotas = prestamos.SelectMany(p => p.Cuota).ToList();
            var cuotasPagadas = todasLasCuotas.Where(c => c.IdEstado == 2).ToList();
            var cuotasVencidasActualmente = todasLasCuotas.Count(c => c.IdEstado != 2 && c.FecVto.Date < DateTime.Today);

            int cuotasPagadasATiempo = 0;
            foreach (var cp in cuotasPagadas)
            {
                var primerPago = cp.Pagos.OrderBy(p => p.FecPago).FirstOrDefault();
                if (primerPago != null && primerPago.FecPago.Date <= cp.FecVto.Date.AddDays(3))
                {
                    cuotasPagadasATiempo++;
                }
                else if (primerPago == null)
                {
                    cuotasPagadasATiempo++;
                }
            }

            decimal porcentajePuntualidad = cuotasPagadas.Any()
                ? Math.Round(((decimal)cuotasPagadasATiempo / cuotasPagadas.Count) * 100, 1)
                : 100m;

            // Base score calculation
            int score = 650;
            var factoresPositivos = new List<string>();
            var factoresNegativos = new List<string>();

            if (totalPrestamos == 0)
            {
                score = 600;
                factoresPositivos.Add("Cliente nuevo sin antecedentes de mora en la entidad.");
            }
            else
            {
                if (porcentajePuntualidad >= 90)
                {
                    score += 150;
                    factoresPositivos.Add($"Excelente tasa de puntualidad histórica ({porcentajePuntualidad}%).");
                }
                else if (porcentajePuntualidad < 60)
                {
                    score -= 150;
                    factoresNegativos.Add($"Baja tasa de puntualidad en pagos anteriores ({porcentajePuntualidad}%).");
                }

                if (prestamosFinalizados > 0)
                {
                    score += Math.Min(100, prestamosFinalizados * 40);
                    factoresPositivos.Add($"{prestamosFinalizados} crédito(s) completado(s) y cancelado(s) exitosamente.");
                }

                if (cuotasVencidasActualmente > 0)
                {
                    score -= (cuotasVencidasActualmente * 120);
                    factoresNegativos.Add($"Posee actualmente {cuotasVencidasActualmente} cuota(s) en mora.");
                }
            }

            // Consultar BCRA
            int? bcraSit = null;
            string? bcraDenom = null;
            try
            {
                long cuitEstimado = 20000000000L + ((long)dni * 10) + 9;
                var deudaBcra = await _bcraService.GetDeudasByCuitAsync(cuitEstimado, cancellationToken);
                if (deudaBcra?.Deudas != null && deudaBcra.Deudas.Any())
                {
                    bcraSit = deudaBcra.Deudas.Max(d => (int)d.Situacion);
                    bcraDenom = deudaBcra.Deudas.FirstOrDefault()?.Entidad;

                    if (bcraSit == 1)
                    {
                        score += 100;
                        factoresPositivos.Add("Central de Deudores BCRA: Situación 1 (Normal / Sin atrasos en el sistema financiero).");
                    }
                    else if (bcraSit == 2)
                    {
                        score -= 80;
                        factoresNegativos.Add("Central de Deudores BCRA: Situación 2 (Seguimiento especial / Atrasos de 31 a 90 días).");
                    }
                    else
                    {
                        score -= 250;
                        factoresNegativos.Add($"Central de Deudores BCRA: Situación {bcraSit} (Riesgo alto / Insolvencia).");
                    }
                }
            }
            catch
            {
                // Fallback silencioso si BCRA no responde
            }

            score = Math.Clamp(score, 100, 990);

            string categoria;
            string nivelRiesgo;
            decimal montoMaximoSugerido;
            string recomendacion;

            if (score >= 850)
            {
                categoria = "A+";
                nivelRiesgo = "Mínimo";
                montoMaximoSugerido = 2500000m;
                recomendacion = "Sujeto de crédito preferencial. Aprobación inmediata recomendada con tasas preferenciales.";
            }
            else if (score >= 720)
            {
                categoria = "A";
                nivelRiesgo = "Bajo";
                montoMaximoSugerido = 1500000m;
                recomendacion = "Excelente perfil crediticio. Aprobación estándar recomendada.";
            }
            else if (score >= 580)
            {
                categoria = "B";
                nivelRiesgo = "Moderado";
                montoMaximoSugerido = 800000m;
                recomendacion = "Perfil aceptable. Se recomienda solicitar garante o recibo de sueldo.";
            }
            else if (score >= 420)
            {
                categoria = "C";
                nivelRiesgo = "Alto";
                montoMaximoSugerido = 350000m;
                recomendacion = "Riesgo elevado. Requiere garantías reales sólidas y cuotas semanales/quincenales cortas.";
            }
            else
            {
                categoria = "D";
                nivelRiesgo = "Crítico";
                montoMaximoSugerido = 0;
                recomendacion = "No recomendable otorgar crédito sin regularizar deudas previas y aval total.";
            }

            return new CreditScoringDTO
            {
                Dni = dni,
                NombreCompleto = $"{prestatario.Nombre} {prestatario.Apellido}".Trim(),
                Score = score,
                Categoria = categoria,
                NivelRiesgo = nivelRiesgo,
                PorcentajePuntualidad = porcentajePuntualidad,
                TotalPrestamosHistoricos = totalPrestamos,
                PrestamosCanceladosExitosamente = prestamosFinalizados,
                CuotasVencidasActualmente = cuotasVencidasActualmente,
                MontoMaximoSugerido = montoMaximoSugerido,
                BcraSituacion = bcraSit,
                BcraDenominacion = bcraDenom,
                FactoresPositivos = factoresPositivos,
                FactoresNegativos = factoresNegativos,
                Recomendacion = recomendacion
            };
        }
    }
}
