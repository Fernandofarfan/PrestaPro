using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.Controllers;
using PrestaPro.Core;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations
{
    public class PrestamoService : IPrestamoService
    {
        private readonly PrestaProContext _context;        
        private readonly ICalculadoraService _calculadora;
        private readonly IPrestamistaService _prestamista;
        private readonly ICurrentUserService _currentUser;

        public PrestamoService(
            PrestaProContext context,
            ICalculadoraService calculadora,
            IPrestamistaService prestamista,
            ICurrentUserService currentUser)  
        {
            _context = context;
            _calculadora = calculadora;
            _prestamista = prestamista;
            _currentUser = currentUser;
        }

        public async Task<List<PrestamoDTO>> GetAll(CancellationToken cancellationToken = default)
        {
            var lista = await _context.Prestamos
                .Include(p => p.DniPrestatarioNavigation)
                .Where(p => p.IdPrestamista == _currentUser.TenantId)
                .OrderByDescending(p => p.FechaOtorgamiento)
                .ToListAsync(cancellationToken);
            return lista.ToDtos();
        }

        public async Task<List<PrestamoDTO>> GetPrestamosByDni(int dni, CancellationToken cancellationToken = default)
        {
            if (dni <= 0) return new List<PrestamoDTO>();

            var lista = await _context.Prestamos
                .Include(p => p.DniPrestatarioNavigation)
                .Include(p => p.Cuota)
                .Where(p => p.DniPrestatario == dni && p.IdPrestamista == _currentUser.TenantId)
                .OrderByDescending(p => p.FechaOtorgamiento)
                .ToListAsync(cancellationToken);

            return lista.ToDtos();
        }

        public async Task<PrestamoDTO> GetPrestamoById(int id, CancellationToken cancellationToken = default)
        {
            if (id <= 0) throw new ArgumentException("ID inválido");

            var prestamo = await _context.Prestamos
                .Include(p => p.DniPrestatarioNavigation)
                .FirstOrDefaultAsync(p => p.IdPrestamo == id && p.IdPrestamista == _currentUser.TenantId, cancellationToken);

            if (prestamo == null) throw new Exception("Préstamo no encontrado");

            return prestamo.ToDto();
        }

        public async Task<List<PrestamoDTO>> GetPrestamoConFiltro(string? nombre, int? estado, int? mesVto, int? anio, CancellationToken cancellationToken = default)
        {
            if (mesVto.HasValue && (mesVto.Value > 12 || mesVto.Value < 1))
                throw new ArgumentException("El mes debe estar contenido entre 1 y 12");

            var query = _context.Prestamos
                .Include(p => p.DniPrestatarioNavigation)
                .Include(p => p.Cuota)
                .Where(p => p.IdPrestamista == _currentUser.TenantId)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(nombre))
            {
                var terms = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                foreach (var term in terms)
                {
                    query = query.Where(p => 
                        p.DniPrestatarioNavigation!.Nombre.Contains(term) || 
                        p.DniPrestatarioNavigation.Apellido.Contains(term) ||
                        p.DniPrestatario.ToString().Contains(term));
                }
            }

            if (estado.HasValue && estado.Value > 0)
                query = query.Where(p => p.IdEstado == estado.Value);

            if (mesVto.HasValue && anio.HasValue)
            {
                query = query.Where(p => p.Cuota.Any(c =>
                    c.FecVto.Month == mesVto.Value &&
                    c.FecVto.Year == anio.Value));
            }

            var resultado = await query.OrderByDescending(p => p.FechaOtorgamiento).ToListAsync(cancellationToken);
            return resultado.ToDtos();
        }

        public async Task<PagedResult<PrestamoDTO>> GetPrestamoPaginadoConFiltro(string? nombre, int? estado, int? mesVto, int? anio, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            if (mesVto.HasValue && (mesVto.Value > 12 || mesVto.Value < 1))
                throw new ArgumentException("El mes debe estar contenido entre 1 y 12");

            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.Prestamos
                .AsNoTracking()
                .Include(p => p.DniPrestatarioNavigation)
                .Include(p => p.Cuota)
                .Where(p => p.IdPrestamista == _currentUser.TenantId)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(nombre))
            {
                var terms = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                foreach (var term in terms)
                {
                    query = query.Where(p => 
                        p.DniPrestatarioNavigation!.Nombre.Contains(term) || 
                        p.DniPrestatarioNavigation.Apellido.Contains(term) ||
                        p.DniPrestatario.ToString().Contains(term));
                }
            }

            if (estado.HasValue && estado.Value > 0)
                query = query.Where(p => p.IdEstado == estado.Value);

            if (mesVto.HasValue && anio.HasValue)
            {
                query = query.Where(p => p.Cuota.Any(c =>
                    c.FecVto.Month == mesVto.Value &&
                    c.FecVto.Year == anio.Value));
            }

            var totalCount = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(p => p.FechaOtorgamiento)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var dtos = items.ToDtos();
            return new PagedResult<PrestamoDTO>(dtos, totalCount, pageNumber, pageSize);
        }

        public async Task<PrestamoDTO> PostPrestamo(PrestamoDTO nvoPrestamo, CancellationToken cancellationToken = default)
        {
            if (nvoPrestamo.MontoOtorgado <= 0)
                throw new ArgumentException("El monto debe ser mayor que cero");

            if (string.IsNullOrWhiteSpace(nvoPrestamo.NombrePrestatario))
                throw new ArgumentException("Ingrese un nombre de prestatario");

            if (nvoPrestamo.CantidadCtas <= 0)
                throw new ArgumentException("Ingrese un número de cuotas válido");

            var tenantId = _currentUser.TenantId;
            if (tenantId <= 0)
                tenantId = await _prestamista.ObtenerIdUsuarioLogueado(cancellationToken);

            if (tenantId <= 0)
                throw new ArgumentException("No se pudo determinar el prestamista logueado");

            var existePrestatario = await _context.Prestatarios
                .AnyAsync(p => p.Dni == nvoPrestamo.DniPrestatario && p.IdPrestamista == tenantId, cancellationToken);

            if (!existePrestatario)
                throw new ArgumentException("El DNI ingresado no está registrado o no pertenece a su cartera de clientes");

            var entidad = nvoPrestamo.ToEntity();
            entidad.IdPrestamista = tenantId;
            entidad.SaldoRestante = entidad.MontoOtorgado;
            entidad.ExcluirDomingos = nvoPrestamo.ExcluirDomingos;
            entidad.ExcluirFeriados = nvoPrestamo.ExcluirFeriados;
            entidad.GastosAdministrativos = nvoPrestamo.GastosAdministrativos;
            entidad.SeguroVida = nvoPrestamo.SeguroVida;
            entidad.HashContrato = nvoPrestamo.HashContrato;

            var prestamistaEntity = await _context.Prestamistas.FindAsync(new object[] { entidad.IdPrestamista }, cancellationToken);
            entidad.TasaMoraDiaria = prestamistaEntity?.TasaMoraDiaria ?? 1.0m;
            entidad.DiasGracia = prestamistaEntity?.DiasGracia ?? 0;

            // Validación de Límites de Uso según Plan SaaS
            var plan = prestamistaEntity?.PlanSuscripcion ?? "Starter";
            var activosActuales = await _context.Prestamos
                .CountAsync(p => p.IdPrestamista == tenantId && p.IdEstado == 1, cancellationToken);

            int limitePlan = plan.ToLower() switch
            {
                "starter" or "demo" or "basico" => 50,
                "pro" or "profesional" => 300,
                "enterprise" or "corporativo" => int.MaxValue,
                _ => 50
            };

            // El tope configurado por el SuperAdmin para la empresa sólo puede reducir el del plan.
            var limiteTenant = prestamistaEntity?.LimiteCreditosActivos ?? 0;
            var limiteMaximo = limiteTenant > 0 ? Math.Min(limitePlan, limiteTenant) : limitePlan;

            if (activosActuales >= limiteMaximo)
            {
                throw new InvalidOperationException($"Ha alcanzado el límite máximo de {limiteMaximo} créditos activos para el plan '{plan}'. Actualice su suscripción a Profesional o Enterprise para continuar otorgando préstamos.");
            }

            if (entidad.FrecuenciaPago <= 0) entidad.FrecuenciaPago = 1;

            entidad.FechaFinEstimada = entidad.FrecuenciaPago switch
            {
                2 => entidad.FechaOtorgamiento.AddDays(15 * entidad.CantidadCtas), // Quincenal
                3 => entidad.FechaOtorgamiento.AddDays(7 * entidad.CantidadCtas),  // Semanal
                4 => entidad.FechaOtorgamiento.AddDays(entidad.CantidadCtas),      // Diario
                _ => entidad.FechaOtorgamiento.AddMonths(entidad.CantidadCtas)     // Mensual
            };

            if (entidad.FechaOtorgamiento > DateTime.Now)
                throw new ArgumentException("La fecha de otorgamiento no puede ser futura");

            if (entidad.IdEstado != 1)
                throw new ArgumentException("El estado debe ser 'Activo'");

            if (entidad.FechaOtorgamiento < DateTime.Now.AddMonths(-24))
                throw new ArgumentException("La fecha de otorgamiento puede ser de hasta 24 meses anteriores");

            if (entidad.FechaOtorgamiento > entidad.Fec1erVto)
                throw new ArgumentException("La fecha del primer vencimiento debe ser posterior a la fecha de otorgamiento");

            if (entidad.IdPrestamista <= 0)
                throw new ArgumentException("No se pudo determinar el prestamista logueado");

            if (entidad.IdSistAmortizacion <= 0)
                throw new ArgumentException("Seleccione un sistema de amortización");

            if (entidad.TasaInteres <= 0)
                throw new ArgumentException("Ingrese una tasa de interés");

            entidad.Cuota ??= new List<Cuota>();
            GenerarCuotas(entidad);
            entidad.SaldoRestante = entidad.Cuota.Sum(c => c.Monto);

            _context.Prestamos.Add(entidad);
            await _context.SaveChangesAsync(cancellationToken);

            var montoDesembolsoEfectivo = Math.Max(0, entidad.MontoOtorgado - entidad.GastosAdministrativos);

            // Registro automático de Egreso en Caja
            _context.CajaMovimientos.Add(new CajaMovimiento
            {
                IdPrestamista = entidad.IdPrestamista,
                Fecha = entidad.FechaOtorgamiento.Date,
                Tipo = "Egreso",
                Concepto = $"Desembolso Préstamo #{entidad.IdPrestamo} - {nvoPrestamo.NombrePrestatario}" + (entidad.GastosAdministrativos > 0 ? $" (Desc. Gastos ${entidad.GastosAdministrativos:N2})" : ""),
                Monto = montoDesembolsoEfectivo,
                MedioPago = "Efectivo",
                IdPrestamo = entidad.IdPrestamo,
                FechaCreacion = DateTime.UtcNow
            });
            await _context.SaveChangesAsync(cancellationToken);

            nvoPrestamo.IdPrestamo = entidad.IdPrestamo;
            return nvoPrestamo;
        }

        public async Task<bool> SoftDelete(int id, CancellationToken cancellationToken = default)
        {
            if (id <= 0) throw new ArgumentException("ID inválido");

            var prestamo = await _context.Prestamos.FindAsync(new object[] { id }, cancellationToken);
            if (prestamo == null || prestamo.IdPrestamista != _currentUser.TenantId)
                throw new ArgumentException("El préstamo indicado no existe");

            if (prestamo.IdEstado == 4) throw new ArgumentException("El préstamo ya se encuentra archivado");
            if (prestamo.IdEstado == 3) throw new ArgumentException("El préstamo indicado está eliminado");

            prestamo.IdEstado = 4; // 4 = Archivado
            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<bool> Delete(int id, CancellationToken cancellationToken = default)
        {
            if (id <= 0) throw new ArgumentException("ID inválido");

            var prestamo = await _context.Prestamos.FindAsync(new object[] { id }, cancellationToken);
            if (prestamo == null || prestamo.IdPrestamista != _currentUser.TenantId)
                throw new ArgumentException("El préstamo indicado no existe");

            if (prestamo.IdEstado == 3) throw new ArgumentException("El préstamo ya se encuentra eliminado");

            if (await TienePagosPendientes(id, cancellationToken))
                throw new ArgumentException("No se pueden eliminar préstamos que aún tengan pagos pendientes");

            prestamo.IdEstado = 3;
            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }

        private async Task<bool> TienePagosPendientes(int idPrestamo, CancellationToken cancellationToken)
        {
            return await _context.Cuotas
                .AnyAsync(c => c.IdPrestamo == idPrestamo && c.IdEstado != 2 && (c.SaldoPendiente ?? c.Monto) > 0, cancellationToken);
        }

        public void GenerarCuotas(Prestamo prestamo)
        {
            var simulacion = _calculadora.CalcularSimulacion(new SimulacionPrestamoEntryDTO
            {
                MontoPrestamo = prestamo.MontoOtorgado,
                CantidadCuotas = prestamo.CantidadCtas,
                InteresMensual = prestamo.TasaInteres,
                FechaInicio = prestamo.FechaOtorgamiento,
                IdSistAmortizacion = prestamo.IdSistAmortizacion,
                FrecuenciaPago = prestamo.FrecuenciaPago,
                ExcluirDomingos = prestamo.ExcluirDomingos,
                ExcluirFeriados = prestamo.ExcluirFeriados
            });

            prestamo.Cuota ??= new List<Cuota>();

            foreach (var cuotaSimulada in simulacion.DetalleCuotas)
            {
                prestamo.Cuota.Add(new Cuota
                {
                    NroCuota = cuotaSimulada.NumeroCuota,
                    Monto = cuotaSimulada.Monto,
                    Interes = cuotaSimulada.Interes,
                    SaldoPendiente = cuotaSimulada.Monto,
                    IdEstado = 1, // 1 = Pendiente
                    FecVto = cuotaSimulada.FechaVencimiento
                        ?? throw new InvalidOperationException("Fecha de vencimiento no calculada")
                });
            }
        }

        public async Task<Prestamo> GetPrestamoEntityById(int id, CancellationToken cancellationToken = default)
        {
            if (id <= 0) throw new ArgumentException("ID inválido");

            var prestamo = await _context.Prestamos
                .FirstOrDefaultAsync(p => p.IdPrestamo == id && p.IdPrestamista == _currentUser.TenantId, cancellationToken);
            if (prestamo == null) throw new Exception("Préstamo no encontrado");

            return prestamo;
        }

        private int CalcularMesesActivo(DateTime inicio, DateTime fin)
        {
            return (fin.Year - inicio.Year) * 12 + fin.Month - inicio.Month;
        }

        public async Task<ResumenPrestamoDTO> GetResumenPrestamo(int prestamoId, CancellationToken cancellationToken = default)
        {
            if (prestamoId <= 0) throw new ArgumentException("ID inválido");

            var prestamo = await _context.Prestamos
                .FirstOrDefaultAsync(p => p.IdPrestamo == prestamoId && p.IdPrestamista == _currentUser.TenantId, cancellationToken);
            if (prestamo == null) throw new Exception("Préstamo no encontrado");

            var cuotas = await _context.Cuotas
                .Where(c => c.IdPrestamo == prestamoId)
                .ToListAsync(cancellationToken);

            var cuotasSaldadas = cuotas.Where(c => c.IdEstado == 2).ToList();

            var pagos = await _context.Pagos
                .Where(p => _context.Cuotas.Any(c => c.IdCuota == p.IdCuota && c.IdPrestamo == prestamoId))
                .ToListAsync(cancellationToken);

            DateTime? ultimaFechaPago = pagos.Any()
                ? pagos.Max(p => p.FecPago)
                : null;

            return new ResumenPrestamoDTO
            {
                IdPrestamo = prestamoId,
                CantidadCuotasOriginales = prestamo.CantidadCtas,
                CantidadCuotasEfectivas = cuotasSaldadas.Count,
                MesesActivo = ultimaFechaPago.HasValue
                    ? CalcularMesesActivo(prestamo.FechaOtorgamiento, ultimaFechaPago.Value)
                    : 0,
                EstadoPrestamo = prestamo.IdEstado
            };
        }

        private async Task<decimal> CalcularMoraPendienteAsync(Prestamo prestamo, IReadOnlyCollection<Cuota> cuotasVencidas, DateTime fechaCalculo, CancellationToken cancellationToken)
        {
            if (cuotasVencidas.Count == 0) return 0;

            var prestamista = await _context.Prestamistas.FindAsync(new object[] { prestamo.IdPrestamista }, cancellationToken);
            var tasaMora = prestamo.TasaMoraDiaria ?? prestamista?.TasaMoraDiaria ?? 1.0m;
            var diasGracia = prestamo.DiasGracia ?? prestamista?.DiasGracia ?? 0;
            var moraCobrada = await _context.ObtenerMoraCobradaAsync(cuotasVencidas.Select(c => c.IdCuota), cancellationToken);

            return cuotasVencidas.Sum(c => Math.Max(0,
                _calculadora.CalcularInteresMoratorio(c.Monto, c.FecVto, fechaCalculo, tasaMora, diasGracia) - moraCobrada.GetValueOrDefault(c.IdCuota)));
        }

        public async Task<RefinanciacionPreviewDTO> GetRefinanciacionPreview(int prestamoId, CancellationToken cancellationToken = default)
        {
            if (prestamoId <= 0) throw new ArgumentException("ID inválido");

            var prestamo = await _context.Prestamos
                .Include(p => p.Cuota)
                .FirstOrDefaultAsync(p => p.IdPrestamo == prestamoId && p.IdPrestamista == _currentUser.TenantId, cancellationToken);

            if (prestamo == null) throw new ArgumentException("Préstamo no encontrado");

            var cuotasPendientes = prestamo.Cuota.Where(c => c.IdEstado == 1 || c.IdEstado == 3).ToList();
            var cuotasVencidas = cuotasPendientes.Where(c => c.FecVto.Date < DateTime.Today).ToList();

            // Deuda consolidada = Capital pendiente + Intereses vencidos (devengados) + Mora pendiente.
            // Los intereses de cuotas futuras no se consolidan: el nuevo plan cobra su propio interés.
            decimal capitalPendiente = cuotasPendientes.Sum(ImputacionFinanciera.CapitalPendiente);
            decimal interesesVencidos = cuotasVencidas.Sum(ImputacionFinanciera.InteresPendiente);
            decimal moraAcumulada = await CalcularMoraPendienteAsync(prestamo, cuotasVencidas, DateTime.Today, cancellationToken);

            decimal totalDeuda = Math.Round(capitalPendiente + interesesVencidos + moraAcumulada, 2);

            return new RefinanciacionPreviewDTO
            {
                IdPrestamoOriginal = prestamoId,
                CapitalPendiente = Math.Round(capitalPendiente, 2),
                InteresesPendientes = Math.Round(interesesVencidos, 2),
                PunitoriosMora = Math.Round(moraAcumulada, 2),
                DeudaTotalConsolidada = totalDeuda,
                QuitaPropuesta = 0,
                NuevoMontoAFinanciar = totalDeuda,
                CuotasPendientesCount = cuotasPendientes.Count,
                CuotasVencidasCount = cuotasVencidas.Count
            };
        }

        public async Task<PrestamoDTO> RefinanciarPrestamo(RefinanciarPrestamoRequestDTO dto, CancellationToken cancellationToken = default)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));

            var preview = await GetRefinanciacionPreview(dto.IdPrestamoAnterior, cancellationToken);

            var prestamoAnterior = await _context.Prestamos
                .Include(p => p.DniPrestatarioNavigation)
                .Include(p => p.Cuota)
                .FirstOrDefaultAsync(p => p.IdPrestamo == dto.IdPrestamoAnterior && p.IdPrestamista == _currentUser.TenantId, cancellationToken);

            if (prestamoAnterior == null) throw new ArgumentException("El préstamo a refinanciar no existe");

            decimal quita = dto.DescuentoQuitaMora ?? 0;
            decimal nuevoCapital = Math.Max(1, preview.DeudaTotalConsolidada - quita);

            using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                // 1. Marcar préstamo anterior como Refinanciado (5)
                prestamoAnterior.IdEstado = 5; // Refinanciado
                foreach (var c in prestamoAnterior.Cuota.Where(c => c.IdEstado == 1 || c.IdEstado == 3))
                {
                    c.IdEstado = 4; // Reprogramada / Refinanciada
                }

                // 2. Crear nuevo préstamo refinanciado
                var nuevoPrestamo = new Prestamo
                {
                    DniPrestatario = prestamoAnterior.DniPrestatario,
                    IdPrestamista = _currentUser.TenantId,
                    MontoOtorgado = nuevoCapital,
                    SaldoRestante = nuevoCapital,
                    CantidadCtas = dto.CantidadCuotasNuevas,
                    TasaInteres = dto.NuevaTasaInteres,
                    FrecuenciaPago = dto.FrecuenciaPago <= 0 ? 1 : dto.FrecuenciaPago,
                    IdSistAmortizacion = dto.IdSistAmortizacion <= 0 ? 1 : dto.IdSistAmortizacion,
                    IdEstado = 1, // Activo
                    FechaOtorgamiento = DateTime.Today,
                    Fec1erVto = dto.Fecha1erVencimiento ?? DateTime.Today.AddMonths(1),
                    Moneda = prestamoAnterior.Moneda,
                    Cuota = new List<Cuota>()
                };

                nuevoPrestamo.FechaFinEstimada = nuevoPrestamo.FrecuenciaPago switch
                {
                    2 => nuevoPrestamo.FechaOtorgamiento.AddDays(15 * nuevoPrestamo.CantidadCtas),
                    3 => nuevoPrestamo.FechaOtorgamiento.AddDays(7 * nuevoPrestamo.CantidadCtas),
                    4 => nuevoPrestamo.FechaOtorgamiento.AddDays(nuevoPrestamo.CantidadCtas),
                    _ => nuevoPrestamo.FechaOtorgamiento.AddMonths(nuevoPrestamo.CantidadCtas)
                };

                GenerarCuotas(nuevoPrestamo);
                nuevoPrestamo.SaldoRestante = nuevoPrestamo.Cuota.Sum(c => c.Monto);

                _context.Prestamos.Add(nuevoPrestamo);
                await _context.SaveChangesAsync(cancellationToken);

                // Movimiento contable en Caja
                _context.CajaMovimientos.Add(new CajaMovimiento
                {
                    IdPrestamista = _currentUser.TenantId,
                    Fecha = DateTime.Today,
                    Tipo = "Refinanciacion",
                    Concepto = $"Refinanciación Préstamo #{prestamoAnterior.IdPrestamo} -> Nuevo Préstamo #{nuevoPrestamo.IdPrestamo} ({prestamoAnterior.DniPrestatarioNavigation?.Nombre} {prestamoAnterior.DniPrestatarioNavigation?.Apellido})",
                    Monto = nuevoCapital,
                    MedioPago = "Ajuste Contable",
                    IdPrestamo = nuevoPrestamo.IdPrestamo,
                    FechaCreacion = DateTime.UtcNow
                });
                await _context.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return nuevoPrestamo.ToDto();
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        public async Task<PayoffPreviewDTO> GetPayoffPreview(int prestamoId, CancellationToken cancellationToken = default)
        {
            if (prestamoId <= 0) throw new ArgumentException("ID inválido");

            var prestamo = await _context.Prestamos
                .Include(p => p.Cuota)
                .Include(p => p.DniPrestatarioNavigation)
                .FirstOrDefaultAsync(p => p.IdPrestamo == prestamoId && p.IdPrestamista == _currentUser.TenantId, cancellationToken);

            if (prestamo == null) throw new ArgumentException("Préstamo no encontrado.");

            var cuotasTotales = prestamo.Cuota.Count;
            var cuotasPagadas = prestamo.Cuota.Count(c => c.IdEstado == 2);
            var cuotasPendientes = prestamo.Cuota.Where(c => c.IdEstado != 2).ToList();
            var nombrePrestatario = $"{prestamo.DniPrestatarioNavigation?.Nombre} {prestamo.DniPrestatarioNavigation?.Apellido}".Trim();

            if (!cuotasPendientes.Any())
            {
                return new PayoffPreviewDTO
                {
                    IdPrestamo = prestamoId,
                    DniPrestatario = prestamo.DniPrestatario,
                    NombrePrestatario = nombrePrestatario,
                    Moneda = prestamo.Moneda,
                    CuotasTotales = cuotasTotales,
                    CuotasPagadas = cuotasPagadas,
                    CuotasPendientes = 0,
                    SaldoTotalSinDescuento = 0,
                    CapitalPendienteNeto = 0,
                    InteresesFuturosBonificados = 0,
                    MoraAcumulada = 0,
                    TotalLiquidacion = 0,
                    AhorroTotal = 0
                };
            }

            var hoy = DateTime.Today;
            var cuotasVencidas = cuotasPendientes.Where(c => c.FecVto.Date < hoy).ToList();
            var cuotasFuturas = cuotasPendientes.Where(c => c.FecVto.Date >= hoy).ToList();

            // Regla de liquidación: se bonifica el 100% del interés no devengado (cuotas futuras); las cuotas
            // vencidas se cancelan por su saldo completo (capital + interés devengado) más la mora pendiente.
            decimal saldoSinDescuento = cuotasPendientes.Sum(ImputacionFinanciera.SaldoCuota);
            decimal capitalPendiente = cuotasPendientes.Sum(ImputacionFinanciera.CapitalPendiente);
            decimal interesesFuturos = cuotasFuturas.Sum(ImputacionFinanciera.InteresPendiente);
            decimal moraAcumulada = await CalcularMoraPendienteAsync(prestamo, cuotasVencidas, hoy, cancellationToken);
            decimal totalLiquidacion = Math.Round(saldoSinDescuento - interesesFuturos + moraAcumulada, 2);

            return new PayoffPreviewDTO
            {
                IdPrestamo = prestamoId,
                DniPrestatario = prestamo.DniPrestatario,
                NombrePrestatario = nombrePrestatario,
                Moneda = prestamo.Moneda,
                CuotasTotales = cuotasTotales,
                CuotasPagadas = cuotasPagadas,
                CuotasPendientes = cuotasPendientes.Count,
                SaldoTotalSinDescuento = Math.Round(saldoSinDescuento, 2),
                CapitalPendienteNeto = Math.Round(capitalPendiente, 2),
                InteresesFuturosBonificados = Math.Round(interesesFuturos, 2),
                MoraAcumulada = Math.Round(moraAcumulada, 2),
                TotalLiquidacion = totalLiquidacion,
                AhorroTotal = Math.Round(interesesFuturos, 2),
                FechaCalculo = DateTime.UtcNow
            };
        }

        public async Task<bool> EjecutarPayoff(int prestamoId, PayoffRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (prestamoId <= 0) throw new ArgumentException("ID inválido");
            if (request.MontoLiquidacion <= 0) throw new ArgumentException("El monto de liquidación debe ser mayor a 0.");
            if (request.DescuentoQuitaMora < 0) throw new ArgumentException("El descuento no puede ser negativo.");

            var cajaCerrada = await _context.CierresCajas
                .AnyAsync(c => c.IdPrestamista == _currentUser.TenantId && c.FechaCierre.Date == DateTime.Today && c.Estado == "Cerrado", cancellationToken);
            if (cajaCerrada)
                throw new InvalidOperationException("La caja del día ya se encuentra cerrada. No se pueden asentar cobros.");

            var preview = await GetPayoffPreview(prestamoId, cancellationToken);
            if (request.MontoLiquidacion + request.DescuentoQuitaMora < preview.TotalLiquidacion - 0.01m)
                throw new ArgumentException($"El monto abonado más el descuento ({request.MontoLiquidacion + request.DescuentoQuitaMora:N2}) no cubre el total de la liquidación ({preview.TotalLiquidacion:N2}). Actualice la liquidación e intente nuevamente.");

            using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                var prestamo = await _context.Prestamos
                    .Include(p => p.Cuota)
                    .Include(p => p.DniPrestatarioNavigation)
                    .FirstOrDefaultAsync(p => p.IdPrestamo == prestamoId && p.IdPrestamista == _currentUser.TenantId, cancellationToken);

                if (prestamo == null) throw new ArgumentException("Préstamo no encontrado.");
                if (prestamo.IdEstado == 2) throw new InvalidOperationException("El préstamo ya se encuentra finalizado.");
                if (prestamo.IdEstado == 3) throw new InvalidOperationException("No se puede liquidar un préstamo eliminado.");

                var cuotasPendientes = prestamo.Cuota.Where(c => c.IdEstado != 2).OrderBy(c => c.NroCuota).ToList();
                if (!cuotasPendientes.Any()) throw new InvalidOperationException("No hay cuotas pendientes para cancelar.");

                // Desglose contable del cobro: 1° mora (neta de la quita), 2° interés devengado, 3° capital.
                var interesesDevengados = cuotasPendientes.Where(c => c.FecVto.Date < DateTime.Today).Sum(ImputacionFinanciera.InteresPendiente);
                var montoMora = Math.Min(request.MontoLiquidacion, Math.Max(0, preview.MoraAcumulada - request.DescuentoQuitaMora));
                var montoInteres = Math.Min(request.MontoLiquidacion - montoMora, interesesDevengados);
                var montoCapital = request.MontoLiquidacion - montoMora - montoInteres;

                foreach (var cuota in cuotasPendientes)
                {
                    cuota.IdEstado = 2; // Saldada
                    cuota.SaldoPendiente = 0;
                }

                prestamo.SaldoRestante = 0;
                prestamo.IdEstado = 2; // Finalizado

                var cuotaReferencia = cuotasPendientes.Last();

                var pago = new Pago
                {
                    IdCuota = cuotaReferencia.IdCuota,
                    IdMedioPago = request.IdMedioPago > 0 ? request.IdMedioPago : 1,
                    Monto = request.MontoLiquidacion,
                    FecPago = DateTime.Today,
                    Estado = ImputacionFinanciera.EstadoPagoAprobado,
                    Saldo = 0,
                    Descuento = request.DescuentoQuitaMora,
                    MontoMora = montoMora,
                    MontoInteres = montoInteres,
                    MontoCapital = montoCapital,
                    IdUsuarioCobrador = _currentUser.PrestamistaId,
                    Observaciones = ImputacionFinanciera.Truncar(string.IsNullOrWhiteSpace(request.Observaciones)
                        ? $"Cancelación Anticipada Total / Libre Deuda - Préstamo #{prestamo.IdPrestamo}"
                        : request.Observaciones, 255)
                };

                await _context.Pagos.AddAsync(pago, cancellationToken);

                var medioPagoDesc = (await _context.MediosDePagos.FindAsync(new object[] { pago.IdMedioPago }, cancellationToken))?.Descripcion ?? "Efectivo";

                _context.CajaMovimientos.Add(new CajaMovimiento
                {
                    IdPrestamista = prestamo.IdPrestamista,
                    Fecha = DateTime.Today,
                    Tipo = "Ingreso",
                    Concepto = ImputacionFinanciera.Truncar($"Liquidación Anticipada Total Préstamo #{prestamo.IdPrestamo} ({prestamo.DniPrestatarioNavigation?.Nombre} {prestamo.DniPrestatarioNavigation?.Apellido})", 255),
                    Monto = request.MontoLiquidacion,
                    MedioPago = medioPagoDesc,
                    IdPrestamo = prestamo.IdPrestamo,
                    PagoNavigation = pago,
                    FechaCreacion = DateTime.UtcNow
                });

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return true;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
    }
}
