#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations
{
    public class ExportService : IExportService
    {
        private readonly PrestaProContext _context;
        private readonly ICurrentUserService _currentUser;

        public ExportService(PrestaProContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<byte[]> ExportPrestamosCsvAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = _currentUser.TenantId;

            var prestamos = await _context.Prestamos
                .Include(p => p.DniPrestatarioNavigation)
                .Where(p => p.IdPrestamista == tenantId && p.IdEstado != 3) // No eliminados
                .OrderByDescending(p => p.FechaOtorgamiento)
                .ToListAsync(cancellationToken);

            var sb = new StringBuilder();
            // Encabezado
            sb.AppendLine("ID Prestamo;DNI Cliente;Nombre Completo;Fecha Otorgamiento;Primer Vencimiento;Monto Otorgado;Saldo Restante;Tasa Interes (%);Cuotas;Frecuencia;Sistema Amortizacion;Estado;Moneda");

            // Cargar mapa de prestatarios en memoria para garantizar resolución 100% incluso en proveedores sin fixup automático
            var prestatariosMap = await _context.Prestatarios
                .Where(pr => pr.IdPrestamista == tenantId)
                .ToDictionaryAsync(pr => pr.Dni, pr => $"{pr.Nombre} {pr.Apellido}".Trim(), cancellationToken);

            foreach (var p in prestamos)
            {
                string nombre = $"{p.DniPrestatarioNavigation?.Nombre} {p.DniPrestatarioNavigation?.Apellido}".Trim();
                if (string.IsNullOrWhiteSpace(nombre) && prestatariosMap.TryGetValue(p.DniPrestatario, out var nom))
                {
                    nombre = nom;
                }
                nombre = nombre.Replace(";", ",");

                var frecuencia = p.FrecuenciaPago switch
                {
                    2 => "Quincenal",
                    3 => "Semanal",
                    4 => "Diario",
                    _ => "Mensual"
                };
                var sistAmort = p.IdSistAmortizacion switch
                {
                    1 => "Frances",
                    2 => "Aleman",
                    3 => "Americano",
                    4 => "Directo",
                    _ => "Frances"
                };
                var estado = p.IdEstado switch
                {
                    1 => "Activo",
                    2 => "Finalizado",
                    3 => "Eliminado",
                    4 => "En Mora",
                    5 => "Refinanciado",
                    _ => "Otro"
                };

                sb.AppendLine($"{p.IdPrestamo};{p.DniPrestatario};{nombre};{p.FechaOtorgamiento:yyyy-MM-dd};{p.Fec1erVto:yyyy-MM-dd};{p.MontoOtorgado.ToString("F2", CultureInfo.InvariantCulture)};{p.SaldoRestante.ToString("F2", CultureInfo.InvariantCulture)};{p.TasaInteres.ToString("F2", CultureInfo.InvariantCulture)};{p.CantidadCtas};{frecuencia};{sistAmort};{estado};{p.Moneda}");
            }

            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }

        public async Task<byte[]> ExportCajaCsvAsync(DateTime? desde = null, DateTime? hasta = null, CancellationToken cancellationToken = default)
        {
            var tenantId = _currentUser.TenantId;

            var query = _context.CajaMovimientos
                .Where(m => m.IdPrestamista == tenantId)
                .AsQueryable();

            if (desde.HasValue) query = query.Where(m => m.Fecha.Date >= desde.Value.Date);
            if (hasta.HasValue) query = query.Where(m => m.Fecha.Date <= hasta.Value.Date);

            var movimientos = await query
                .OrderByDescending(m => m.Fecha)
                .ThenByDescending(m => m.IdMovimiento)
                .ToListAsync(cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("ID Movimiento;Fecha;Tipo;Concepto;Monto;Medio de Pago;ID Prestamo;ID Pago;Observaciones");

            foreach (var m in movimientos)
            {
                var concepto = (m.Concepto ?? "").Replace(";", ",");
                var observaciones = (m.Observaciones ?? "").Replace(";", ",");
                var medio = (m.MedioPago ?? "Efectivo").Replace(";", ",");

                sb.AppendLine($"{m.IdMovimiento};{m.Fecha:yyyy-MM-dd};{m.Tipo};{concepto};{m.Monto.ToString("F2", CultureInfo.InvariantCulture)};{medio};{m.IdPrestamo?.ToString() ?? ""};{m.IdPago?.ToString() ?? ""};{observaciones}");
            }

            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }

        public async Task<byte[]> ExportPrestatariosCsvAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = _currentUser.TenantId;

            var clientes = await _context.Prestatarios
                .Include(p => p.IdGaranteNavigation)
                .Include(p => p.Prestamos)
                .Where(p => p.IdPrestamista == tenantId)
                .OrderBy(p => p.Apellido)
                .ThenBy(p => p.Nombre)
                .ToListAsync(cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("DNI;Nombre;Apellido;Telefono;Correo;Domicilio;CUIL;Ocupacion;Garante;Creditos Activos;Saldo Deuda Total");

            foreach (var c in clientes)
            {
                var garante = c.IdGaranteNavigation != null ? $"{c.IdGaranteNavigation.Nombre} {c.IdGaranteNavigation.Apellido}".Trim().Replace(";", ",") : "";
                var creditosActivos = c.Prestamos.Count(p => p.IdEstado == 1);
                var saldoTotal = c.Prestamos.Where(p => p.IdEstado == 1).Sum(p => p.SaldoRestante);

                sb.AppendLine($"{c.Dni};{(c.Nombre ?? "").Replace(";", ",")};{(c.Apellido ?? "").Replace(";", ",")};{(c.Telefono ?? "").Replace(";", ",")};{(c.Correo ?? "").Replace(";", ",")};{(c.Domicilio ?? "").Replace(";", ",")};{c.Cuil ?? ""};{(c.Ocupacion ?? "").Replace(";", ",")};{garante};{creditosActivos};{saldoTotal.ToString("F2", CultureInfo.InvariantCulture)}");
            }

            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }

        public async Task<byte[]> ExportRendicionCobradoresCsvAsync(DateTime? fecha = null, CancellationToken cancellationToken = default)
        {
            var targetDate = (fecha ?? DateTime.Today).Date;
            var tenantId = _currentUser.TenantId;

            var pagos = await _context.Pagos
                .Include(p => p.IdMedioPagoNavigation)
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c!.IdPrestamoNavigation)
                        .ThenInclude(pr => pr.DniPrestatarioNavigation)
                .Where(p => p.IdCuotaNavigation!.IdPrestamoNavigation.IdPrestamista == tenantId
                         && p.FecPago.Date == targetDate
                         && p.Estado == "Aprobado")
                .OrderByDescending(p => p.IdPago)
                .ToListAsync(cancellationToken);

            var miembros = await _context.Prestamistas
                .Where(p => p.EmpresaId == tenantId || p.Id == tenantId)
                .ToDictionaryAsync(m => m.Id, cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("ID Pago;Fecha;ID Cobrador;Nombre Cobrador;ID Prestamo;Nro Cuota;DNI Cliente;Cliente;Monto Cobrado;Monto Mora;Monto Interes;Monto Capital;Medio Pago;Hash Comprobante");

            foreach (var p in pagos)
            {
                var cobradorId = p.IdUsuarioCobrador ?? tenantId;
                miembros.TryGetValue(cobradorId, out var cobrador);
                var nombreCobrador = cobrador != null ? $"{cobrador.Nombre} {cobrador.Apellido}".Trim().Replace(";", ",") : $"Cobrador #{cobradorId}";

                var prestamo = p.IdCuotaNavigation?.IdPrestamoNavigation;
                var prestatario = prestamo?.DniPrestatarioNavigation;
                var nombreCliente = prestatario != null ? $"{prestatario.Nombre} {prestatario.Apellido}".Trim().Replace(";", ",") : "";
                var medioPago = p.IdMedioPagoNavigation?.Descripcion ?? "Efectivo";

                sb.AppendLine($"{p.IdPago};{p.FecPago:yyyy-MM-dd};{cobradorId};{nombreCobrador};{prestamo?.IdPrestamo};{p.IdCuotaNavigation?.NroCuota};{prestatario?.Dni};{nombreCliente};{p.Monto.ToString("F2", CultureInfo.InvariantCulture)};{p.MontoMora.ToString("F2", CultureInfo.InvariantCulture)};{p.MontoInteres.ToString("F2", CultureInfo.InvariantCulture)};{p.MontoCapital.ToString("F2", CultureInfo.InvariantCulture)};{medioPago};{p.HashComprobante ?? ""}");
            }

            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }

        public async Task<byte[]> ExportCarteraAgingCsvAsync(CancellationToken cancellationToken = default)
        {
            var tenantId = _currentUser.TenantId;
            var today = DateTime.Today;

            var cuotasPendientes = await _context.Cuotas
                .Include(c => c.IdPrestamoNavigation)
                    .ThenInclude(p => p.DniPrestatarioNavigation)
                .Where(c => c.IdPrestamoNavigation.IdPrestamista == tenantId
                         && c.IdPrestamoNavigation.IdEstado == 1
                         && c.IdEstado != 2)
                .OrderBy(c => c.FecVto)
                .ToListAsync(cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("ID Prestamo;DNI Cliente;Nombre Completo;Telefono;Nro Cuota;Fecha Vencimiento;Saldo Pendiente;Dias Atraso;Tramo Aging;Moneda");

            foreach (var c in cuotasPendientes)
            {
                var prestamo = c.IdPrestamoNavigation;
                var prestatario = prestamo?.DniPrestatarioNavigation;
                var nombre = $"{prestatario?.Nombre} {prestatario?.Apellido}".Trim().Replace(";", ",");
                var saldo = c.SaldoPendiente ?? c.Monto;

                var diasAtraso = (today - c.FecVto.Date).Days;
                if (diasAtraso < 0) diasAtraso = 0;

                var tramo = diasAtraso switch
                {
                    0 => "Al Dia / A Vencer",
                    <= 30 => "1 a 30 dias",
                    <= 60 => "31 a 60 dias",
                    <= 90 => "61 a 90 dias",
                    _ => "Mas de 90 dias"
                };

                sb.AppendLine($"{prestamo?.IdPrestamo};{prestatario?.Dni};{nombre};{prestatario?.Telefono ?? ""};{c.NroCuota};{c.FecVto:yyyy-MM-dd};{saldo.ToString("F2", CultureInfo.InvariantCulture)};{diasAtraso};{tramo};{prestamo?.Moneda ?? "ARS"}");
            }

            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }

        public async Task<byte[]> ExportarEstadoCuentaClienteAsync(int dni, CancellationToken cancellationToken = default)
        {
            var tenantId = _currentUser.TenantId;

            var prestatario = await _context.Prestatarios
                .Include(p => p.IdGaranteNavigation)
                .FirstOrDefaultAsync(p => p.Dni == dni && p.IdPrestamista == tenantId, cancellationToken);

            if (prestatario == null)
            {
                throw new ArgumentException($"No se encontró el cliente con DNI {dni} en su cartera.");
            }

            var prestamos = await _context.Prestamos
                .Include(p => p.Cuota)
                .Where(p => p.DniPrestatario == dni && p.IdPrestamista == tenantId)
                .OrderByDescending(p => p.FechaOtorgamiento)
                .ToListAsync(cancellationToken);

            var prestamosIds = prestamos.Select(p => p.IdPrestamo).ToList();
            var cuotasIds = prestamos.SelectMany(p => p.Cuota).Select(c => c.IdCuota).ToList();

            var pagos = await _context.Pagos
                .Include(p => p.IdMedioPagoNavigation)
                .Include(p => p.IdCuotaNavigation)
                .Where(p => cuotasIds.Contains(p.IdCuota))
                .OrderByDescending(p => p.FecPago)
                .ToListAsync(cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("==================================================================================");
            sb.AppendLine($"ESTADO DE CUENTA CONSOLIDADO - PRESTAPRO ENTERPRISE");
            sb.AppendLine($"Fecha de Emision: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            sb.AppendLine("==================================================================================");
            sb.AppendLine($"CLIENTE: {prestatario.Apellido}, {prestatario.Nombre}");
            sb.AppendLine($"DNI: {prestatario.Dni} | CUIL: {prestatario.Cuil ?? "N/A"} | Telefono: {prestatario.Telefono ?? "N/A"}");
            sb.AppendLine($"Domicilio: {prestatario.Domicilio ?? "N/A"} | Correo: {prestatario.Correo ?? "N/A"}");
            if (prestatario.IdGaranteNavigation != null)
            {
                sb.AppendLine($"Garante: {prestatario.IdGaranteNavigation.Apellido}, {prestatario.IdGaranteNavigation.Nombre} (Tel: {prestatario.IdGaranteNavigation.Telefono ?? "N/A"})");
            }
            sb.AppendLine("----------------------------------------------------------------------------------");
            sb.AppendLine();

            sb.AppendLine("=== RESUMEN DE CREDITOS ===");
            sb.AppendLine("ID Prestamo;Fecha Otorgamiento;Monto Otorgado;Moneda;Cuotas;Tasa Interes (%);Saldo Restante;Estado");

            decimal totalCapitalOtorgado = 0;
            decimal totalSaldoDeuda = 0;

            foreach (var p in prestamos)
            {
                var estado = p.IdEstado switch
                {
                    1 => "Activo",
                    2 => "Finalizado",
                    3 => "Eliminado",
                    4 => "Archivado",
                    5 => "Refinanciado",
                    _ => "Otro"
                };

                totalCapitalOtorgado += p.MontoOtorgado;
                if (p.IdEstado == 1) totalSaldoDeuda += p.SaldoRestante;

                sb.AppendLine($"{p.IdPrestamo};{p.FechaOtorgamiento:yyyy-MM-dd};{p.MontoOtorgado.ToString("F2", CultureInfo.InvariantCulture)};{p.Moneda};{p.CantidadCtas};{p.TasaInteres.ToString("F2", CultureInfo.InvariantCulture)};{p.SaldoRestante.ToString("F2", CultureInfo.InvariantCulture)};{estado}");
            }

            sb.AppendLine();
            sb.AppendLine("=== DETALLE HISTORICO DE CUOTAS ===");
            sb.AppendLine("ID Prestamo;Nro Cuota;Vencimiento;Monto Total;Interes;Saldo Pendiente;Estado");

            foreach (var p in prestamos)
            {
                foreach (var c in p.Cuota.OrderBy(cu => cu.NroCuota))
                {
                    var estadoCuota = c.IdEstado switch
                    {
                        1 => "Pendiente",
                        2 => "Saldada",
                        3 => "Vencida",
                        4 => "Refinanciada",
                        _ => "Pendiente"
                    };

                    sb.AppendLine($"{p.IdPrestamo};{c.NroCuota};{c.FecVto:yyyy-MM-dd};{c.Monto.ToString("F2", CultureInfo.InvariantCulture)};{(c.Interes ?? 0).ToString("F2", CultureInfo.InvariantCulture)};{(c.SaldoPendiente ?? c.Monto).ToString("F2", CultureInfo.InvariantCulture)};{estadoCuota}");
                }
            }

            sb.AppendLine();
            sb.AppendLine("=== HISTORIAL DE PAGOS Y COBRANZAS ===");
            sb.AppendLine("ID Pago;Fecha Pago;Nro Cuota;Monto Cobrado;Monto Mora;Monto Interes;Monto Capital;Medio Pago;Estado;Hash Comprobante");

            decimal totalCobradoHistorico = 0;
            decimal totalMoraHistorica = 0;

            foreach (var pg in pagos)
            {
                var medio = pg.IdMedioPagoNavigation?.Descripcion ?? "Efectivo";
                totalCobradoHistorico += pg.Monto;
                totalMoraHistorica += pg.MontoMora;

                sb.AppendLine($"{pg.IdPago};{pg.FecPago:yyyy-MM-dd};{pg.IdCuotaNavigation?.NroCuota};{pg.Monto.ToString("F2", CultureInfo.InvariantCulture)};{pg.MontoMora.ToString("F2", CultureInfo.InvariantCulture)};{pg.MontoInteres.ToString("F2", CultureInfo.InvariantCulture)};{pg.MontoCapital.ToString("F2", CultureInfo.InvariantCulture)};{medio};{pg.Estado};{pg.HashComprobante ?? ""}");
            }

            sb.AppendLine();
            sb.AppendLine("=== BALANCE CONSOLIDADO ===");
            sb.AppendLine($"Total Capital Otorgado: ${totalCapitalOtorgado.ToString("F2", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"Total Recaudado Historico: ${totalCobradoHistorico.ToString("F2", CultureInfo.InvariantCulture)} (Mora incluida: ${totalMoraHistorica.ToString("F2", CultureInfo.InvariantCulture)})");
            sb.AppendLine($"Saldo Deudor Activo Actual: ${totalSaldoDeuda.ToString("F2", CultureInfo.InvariantCulture)}");
            sb.AppendLine("==================================================================================");

            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }
    }
}
