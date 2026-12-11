using Microsoft.EntityFrameworkCore;
using PrestaPro.DTOs.Dashboard;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations;
    public class DashboardService : IDashboardService
    {
        private readonly PrestaProContext _context;
        private readonly ICuotaService _cuotaService;
        private readonly ICurrentUserService _currentUser;

        public DashboardService(PrestaProContext context, ICuotaService cuotaService, ICurrentUserService currentUser)
        {
            _context = context;
            _cuotaService = cuotaService;
            _currentUser = currentUser;
        }

        private IQueryable<Prestamo> PrestamosPropias() =>
            _context.Prestamos.Where(p => p.IdPrestamista == _currentUser.TenantId);

        private IQueryable<Cuota> CuotasPropias() =>
            _context.Cuotas.Where(c => c.IdPrestamoNavigation.IdPrestamista == _currentUser.TenantId);

        private IQueryable<Pago> PagosPropias() =>
            _context.Pagos.Where(p => p.IdCuotaNavigation!.IdPrestamoNavigation.IdPrestamista == _currentUser.TenantId);

        public async Task<DashboardKpisDTO> GetKpisAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
        {
            bool hasFilter = from.HasValue || to.HasValue;
            var startDate = from ?? DateTime.MinValue;
            var endDate = to ?? DateTime.MaxValue;

            IQueryable<Prestamo> prestamosQuery = PrestamosPropias();
            if (hasFilter)
            {
                prestamosQuery = prestamosQuery.Where(p => p.FechaOtorgamiento >= startDate && p.FechaOtorgamiento <= endDate);
            }
            var totalPrestado = await prestamosQuery.SumAsync(p => p.MontoOtorgado, cancellationToken);

            var capitalPendiente = await CuotasPropias()
                .Where(c => c.IdEstado == 1 || c.IdEstado == 3) // 1 = Pendiente, 3 = Vencida
                .SumAsync(c => c.Monto - (c.Interes ?? 0), cancellationToken);

            IQueryable<Pago> pagosQuery = PagosPropias();
            if (hasFilter)
            {
                pagosQuery = pagosQuery.Where(p => p.FecPago >= startDate && p.FecPago <= endDate);
            }
            
            var totalCobrado = await pagosQuery.SumAsync(p => p.Monto, cancellationToken);

            var totalInteresCobrado = await pagosQuery
                .Join(_context.Cuotas,
                      p => p.IdCuota,
                      c => c.IdCuota,
                      (p, c) => new { PagoMonto = p.Monto, CuotaMonto = c.Monto, CuotaInteres = c.Interes ?? 0 })
                .Where(x => x.CuotaMonto > 0)
                .SumAsync(x => x.PagoMonto * x.CuotaInteres / x.CuotaMonto, cancellationToken);

            var totalEnMora = await CuotasPropias()
                .Where(c => c.IdEstado == 3) // 3 = Vencida
                .SumAsync(c => c.Monto, cancellationToken);

            decimal porcentajeMorosidad = 0;
            if (capitalPendiente > 0)
                porcentajeMorosidad = (totalEnMora / capitalPendiente) * 100;

            decimal rentabilidad = 0;
            if (totalPrestado > 0)
                rentabilidad = (totalInteresCobrado / totalPrestado) * 100;

            return new DashboardKpisDTO
            {
                TotalPrestadoHistorico = totalPrestado,
                CapitalPendiente = capitalPendiente,
                TotalCobrado = totalCobrado,
                TotalInteresCobrado = totalInteresCobrado,
                TotalEnMora = totalEnMora,
                PorcentajeMorosidad = Math.Round(porcentajeMorosidad, 2),
                Rentabilidad = Math.Round(rentabilidad, 2)
            };
        }

        public async Task<List<GraficoDatoDTO>> GetProyeccionFlujoCajaAsync(CancellationToken cancellationToken = default)
        {
            var today = DateTime.Today;
            var endDate = today.AddDays(28);

            var cuotas = await CuotasPropias()
                .Include(c => c.IdEstadoNavigation)
                .Where(c => c.IdEstadoNavigation.Descripcion == "Pendiente"
                        && c.FecVto >= today && c.FecVto <= endDate)
                .Select(c => new { c.FecVto, c.Monto })
                .ToListAsync(cancellationToken);

            var result = new List<GraficoDatoDTO>();
            for (int i = 0; i < 4; i++)
            {
                var startWeek = today.AddDays(i * 7);
                var endWeek = startWeek.AddDays(6);
                var sum = cuotas.Where(c => c.FecVto >= startWeek && c.FecVto <= endWeek).Sum(c => c.Monto);
                
                result.Add(new GraficoDatoDTO 
                { 
                    Etiqueta = $"Semana del {startWeek:dd/MM}", 
                    Valor = sum 
                });
            }
            return result;
        }

        public async Task<List<SerieTiempoDTO>> GetEvolucionColocacionAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
        {
             var query = PrestamosPropias();

            if (from.HasValue)
                query = query.Where(p => p.FechaOtorgamiento >= from.Value);
            
            if (to.HasValue)
                query = query.Where(p => p.FechaOtorgamiento <= to.Value);

            return await query
                .GroupBy(p => new { p.FechaOtorgamiento.Year, p.FechaOtorgamiento.Month })
                .Select(g => new SerieTiempoDTO
                {
                    Anio = g.Key.Year,
                    Mes = g.Key.Month,
                    Valor = g.Sum(p => p.MontoOtorgado)
                })
                .OrderBy(x => x.Anio)
                .ThenBy(x => x.Mes)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<GraficoDatoDTO>> GetComposicionRiesgoAsync(CancellationToken cancellationToken = default)
        {
            var today = DateTime.Today;
            var vencidas = await CuotasPropias()
                .Include(c => c.IdEstadoNavigation)
                .Where(c => c.IdEstadoNavigation.Descripcion == "Vencida")
                .Select(c => new { c.FecVto, c.Monto })
                .ToListAsync(cancellationToken);

            return new List<GraficoDatoDTO>
            {
                new GraficoDatoDTO { Etiqueta = "1-30 Días", Valor = vencidas.Where(c => (today - c.FecVto).Days <= 30).Sum(c => c.Monto) },
                new GraficoDatoDTO { Etiqueta = "31-60 Días", Valor = vencidas.Where(c => (today - c.FecVto).Days > 30 && (today - c.FecVto).Days <= 60).Sum(c => c.Monto) },
                new GraficoDatoDTO { Etiqueta = "61-90 Días", Valor = vencidas.Where(c => (today - c.FecVto).Days > 60 && (today - c.FecVto).Days <= 90).Sum(c => c.Monto) },
                new GraficoDatoDTO { Etiqueta = "+90 Días", Valor = vencidas.Where(c => (today - c.FecVto).Days > 90).Sum(c => c.Monto) }
            };
        }

        public async Task<List<GraficoDatoDTO>> GetPrestamosPorEstadoAsync(CancellationToken cancellationToken = default)
        {
            return await PrestamosPropias()
                .Include(p => p.IdEstadoNavigation)
                .GroupBy(p => p.IdEstadoNavigation!.Descripcion)
                .Select(g => new GraficoDatoDTO
                {
                    Etiqueta = g.Key,
                    Valor = g.Count()
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<List<SerieTiempoDTO>> GetFlujoCobranzasAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
        {
            var query = PagosPropias();

            if (from.HasValue)
                query = query.Where(p => p.FecPago >= from.Value);
            
            if (to.HasValue)
                query = query.Where(p => p.FecPago <= to.Value);

            return await query
                .GroupBy(p => new { p.FecPago.Year, p.FecPago.Month })
                .Select(g => new SerieTiempoDTO
                {
                    Anio = g.Key.Year,
                    Mes = g.Key.Month,
                    Valor = g.Sum(p => p.Monto)
                })
                .OrderBy(x => x.Anio)
                .ThenBy(x => x.Mes)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<MorosidadDetalleDTO>> GetMorosidadDetalladaAsync(CancellationToken cancellationToken = default)
        {
            var query =
                from c in _context.Cuotas
                join p in _context.Prestamos on c.IdPrestamo equals p.IdPrestamo
                join cl in _context.Prestatarios on new { p.IdPrestamista, Dni = p.DniPrestatario } equals new { cl.IdPrestamista, cl.Dni }
                join ec in _context.EstadosCuotas on c.IdEstado equals ec.IdEstado
                where ec.Descripcion == "Vencida"
                      && p.IdPrestamista == _currentUser.TenantId
                select new MorosidadDetalleDTO
                {
                    Cliente = cl.Nombre + " " + cl.Apellido,
                    FechaVencimiento = c.FecVto,
                    DiasAtraso = (DateTime.Now - c.FecVto).Days,
                    MontoAdeudado = c.Monto
                };

            return await query.ToListAsync(cancellationToken);
        }

        public async Task<List<CuotaVencerDTO>> GetCuotasAVencerAsync(CancellationToken cancellationToken = default)
        {
            var today = DateTime.Today;
            var limitDate = today.AddDays(15);

            var query =
                from c in _context.Cuotas
                join p in _context.Prestamos on c.IdPrestamo equals p.IdPrestamo
                join cl in _context.Prestatarios on new { p.IdPrestamista, Dni = p.DniPrestatario } equals new { cl.IdPrestamista, cl.Dni }
                join ec in _context.EstadosCuotas on c.IdEstado equals ec.IdEstado
                where ec.Descripcion == "Pendiente"
                      && c.FecVto >= today
                      && c.FecVto <= limitDate
                      && p.IdPrestamista == _currentUser.TenantId
                select new CuotaVencerDTO
                {
                    IdCuota = c.IdCuota,
                    IdPrestamo = c.IdPrestamo,
                    NroCuota = c.NroCuota,
                    NombrePrestatario = cl.Nombre,
                    ApellidoPrestatario = cl.Apellido,
                    DniPrestatario = cl.Dni,
                    FechaVencimiento = c.FecVto,
                    Monto = c.Monto
                };

            // La diferencia en días se calcula en memoria: PostgreSQL no traduce la resta de fechas a TimeSpan.
            var cuotas = await query.OrderBy(x => x.FechaVencimiento).ToListAsync(cancellationToken);
            cuotas.ForEach(c => c.DiasParaVencer = (c.FechaVencimiento.Date - today).Days);
            return cuotas;
        }

        public async Task<List<TransactionDTO>> GetRecentTransactionsAsync(CancellationToken cancellationToken = default)
        {
            var loans = await PrestamosPropias()
                .Include(p => p.DniPrestatarioNavigation)
                .Include(p => p.IdEstadoNavigation)
                .OrderByDescending(p => p.FechaOtorgamiento)
                .Take(5)
                .Select(p => new TransactionDTO
                {
                    Type = "Prestamo",
                    Date = p.FechaOtorgamiento,
                    Amount = p.MontoOtorgado,
                    EntityName = p.DniPrestatarioNavigation!.Nombre + " " + p.DniPrestatarioNavigation!.Apellido,
                    Status = p.IdEstadoNavigation!.Descripcion
                })
                .ToListAsync(cancellationToken);

            var payments = await PagosPropias()
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c!.IdPrestamoNavigation)
                        .ThenInclude(pr => pr.DniPrestatarioNavigation)
                .OrderByDescending(p => p.FecPago)
                .Take(5)
                .Select(p => new TransactionDTO
                {
                    Type = "Pago",
                    Date = p.FecPago,
                    Amount = p.Monto,
                    EntityName = p.IdCuotaNavigation!.IdPrestamoNavigation.DniPrestatarioNavigation!.Nombre + " " + p.IdCuotaNavigation!.IdPrestamoNavigation.DniPrestatarioNavigation!.Apellido,
                    Status = "Completado"
                })
                .ToListAsync(cancellationToken);

            return loans.Concat(payments)
                .OrderByDescending(x => x.Date)
                .Take(10)
                .ToList();
        }

        public async Task<List<GraficoDatoDTO>> GetRankingClientesDeudaAsync(CancellationToken cancellationToken = default)
        {
            return await CuotasPropias()
                .Include(c => c.IdEstadoNavigation)
                .Include(c => c.IdPrestamoNavigation)
                    .ThenInclude(p => p.DniPrestatarioNavigation)
                .Include(c => c.IdPrestamoNavigation.IdEstadoNavigation)
                .Where(c => c.IdPrestamoNavigation.IdEstadoNavigation!.Descripcion == "Activo"
                         && (c.IdEstadoNavigation.Descripcion == "Pendiente"
                          || c.IdEstadoNavigation.Descripcion == "Vencida"))
                .GroupBy(c => new
                {
                    c.IdPrestamoNavigation.DniPrestatarioNavigation!.Nombre,
                    c.IdPrestamoNavigation.DniPrestatarioNavigation.Apellido
                })
                .Select(g => new GraficoDatoDTO
                {
                    Etiqueta = g.Key.Nombre + " " + g.Key.Apellido,
                    Valor = g.Sum(c => c.Monto - (c.Interes ?? 0))
                })
                .OrderByDescending(x => x.Valor)
                .Take(10)
                .ToListAsync(cancellationToken);
        }

        public async Task<AnalistaTasaDTO> GetAnalisisTasasAsync(CancellationToken cancellationToken = default)
        {
            var prestamos = await PrestamosPropias().ToListAsync(cancellationToken);

            if (!prestamos.Any())
                return new AnalistaTasaDTO();

            var promedio = prestamos.Average(p => p.TasaInteres);

            return new AnalistaTasaDTO
            {
                TasaPromedioGlobal = Math.Round(promedio, 2),
                DistribucionPorRango = new List<GraficoDatoDTO>
                {
                    new GraficoDatoDTO { Etiqueta = "< 20%", Valor = prestamos.Count(p => p.TasaInteres < 20) },
                    new GraficoDatoDTO { Etiqueta = "20% - 30%", Valor = prestamos.Count(p => p.TasaInteres >= 20 && p.TasaInteres <= 30) },
                    new GraficoDatoDTO { Etiqueta = "> 30%", Valor = prestamos.Count(p => p.TasaInteres > 30) }
                }
            };
        }

        public async Task<List<SerieTiempoDTO>> GetEvolucionSaldoAsync(CancellationToken cancellationToken = default)
        {
            var loans = await PrestamosPropias()
                .Select(p => new { p.FechaOtorgamiento.Year, p.FechaOtorgamiento.Month, Monto = p.MontoOtorgado })
                .ToListAsync(cancellationToken);

            var payments = await PagosPropias()
                .Select(p => new { p.FecPago.Year, p.FecPago.Month, Monto = -p.Monto })
                .ToListAsync(cancellationToken);

            var eventos = loans.Concat(payments)
                .GroupBy(e => new { e.Year, e.Month })
                .OrderBy(g => g.Key.Year)
                .ThenBy(g => g.Key.Month);

            decimal saldo = 0;
            var result = new List<SerieTiempoDTO>();

            foreach (var g in eventos)
            {
                saldo += g.Sum(x => x.Monto);
                result.Add(new SerieTiempoDTO
                {
                    Anio = g.Key.Year,
                    Mes = g.Key.Month,
                    Valor = saldo
                });
            }

            return result;
        }

        public async Task<AgingMoraDTO> GetAgingMoraAsync(CancellationToken cancellationToken = default)
        {
            await _cuotaService.ActualizarCuotasVencidas(cancellationToken);

            var cuotasPendientes = await CuotasPropias()
                .Include(c => c.IdEstadoNavigation)
                .Include(c => c.IdPrestamoNavigation)
                .Where(c => c.IdEstadoNavigation.Descripcion == "Pendiente" || c.IdEstadoNavigation.Descripcion == "Vencida")
                .ToListAsync(cancellationToken);

            var today = DateTime.Today;

            var cuotasConAtraso = cuotasPendientes.Select(c => new
            {
                Cuota = c,
                Monto = c.SaldoPendiente ?? c.Monto,
                DiasAtraso = (today - c.FecVto.Date).Days,
                Dni = c.IdPrestamoNavigation.DniPrestatario
            }).ToList();

            var tramoAlDia = cuotasConAtraso.Where(x => x.DiasAtraso <= 0).ToList();
            var tramo1a30 = cuotasConAtraso.Where(x => x.DiasAtraso >= 1 && x.DiasAtraso <= 30).ToList();
            var tramo31a60 = cuotasConAtraso.Where(x => x.DiasAtraso >= 31 && x.DiasAtraso <= 60).ToList();
            var tramo61a90 = cuotasConAtraso.Where(x => x.DiasAtraso >= 61 && x.DiasAtraso <= 90).ToList();
            var tramoMas90 = cuotasConAtraso.Where(x => x.DiasAtraso > 90).ToList();

            decimal totalCartera = cuotasConAtraso.Sum(x => x.Monto);
            decimal totalEnMora = tramo1a30.Sum(x => x.Monto) + tramo31a60.Sum(x => x.Monto) + tramo61a90.Sum(x => x.Monto) + tramoMas90.Sum(x => x.Monto);
            decimal totalVigente = tramoAlDia.Sum(x => x.Monto);

            TramoMoraDTO BuildTramo(string rango, List<dynamic> items)
            {
                decimal monto = items.Sum(x => (decimal)x.Monto);
                return new TramoMoraDTO
                {
                    Rango = rango,
                    MontoTotal = monto,
                    CantidadCuotas = items.Count,
                    CantidadPrestatarios = items.Select(x => (int)x.Dni).Distinct().Count(),
                    PorcentajeDelTotal = totalCartera > 0 ? Math.Round((monto / totalCartera) * 100m, 1) : 0
                };
            }

            return new AgingMoraDTO
            {
                TotalCarteraVigente = totalVigente,
                TotalCarteraEnMora = totalEnMora,
                Tramos = new List<TramoMoraDTO>
                {
                    BuildTramo("Al Día", tramoAlDia.Cast<dynamic>().ToList()),
                    BuildTramo("1 - 30 Días", tramo1a30.Cast<dynamic>().ToList()),
                    BuildTramo("31 - 60 Días", tramo31a60.Cast<dynamic>().ToList()),
                    BuildTramo("61 - 90 Días", tramo61a90.Cast<dynamic>().ToList()),
                    BuildTramo("+90 Días", tramoMas90.Cast<dynamic>().ToList())
                }
            };
        }
    }
