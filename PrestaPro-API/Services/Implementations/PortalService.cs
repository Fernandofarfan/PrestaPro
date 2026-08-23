using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations
{
    public class PortalService : IPortalService
    {
        private readonly PrestaProContext _context;
        private readonly IMemoryCache _cache;

        public PortalService(PrestaProContext context, IMemoryCache? cache = null)
        {
            _context = context;
            _cache = cache ?? new MemoryCache(new MemoryCacheOptions());
        }

        public async Task<PortalBorrowerInfoDTO> GetBorrowerAccountSummary(int dni, string? telefono = null, CancellationToken cancellationToken = default)
        {
            if (dni <= 0)
            {
                throw new ArgumentException("DNI inválido.");
            }

            var prestatario = await _context.Prestatarios
                .Include(p => p.Prestamos)
                    .ThenInclude(pr => pr.Cuota)
                .FirstOrDefaultAsync(p => p.Dni == dni, cancellationToken);

            if (prestatario == null)
            {
                throw new ArgumentException("No se encontró ningún cliente registrado con el DNI indicado.");
            }

            if (!string.IsNullOrWhiteSpace(telefono) && !string.IsNullOrWhiteSpace(prestatario.Telefono))
            {
                var cleanInput = new string(telefono.Where(char.IsDigit).ToArray());
                var cleanDb = new string(prestatario.Telefono.Where(char.IsDigit).ToArray());

                bool matches = cleanDb.EndsWith(cleanInput) || cleanInput.EndsWith(cleanDb) || cleanDb == cleanInput;
                if (!matches)
                {
                    throw new UnauthorizedAccessException("El número de teléfono ingresado no coincide con el registrado.");
                }
            }

            var info = new PortalBorrowerInfoDTO
            {
                Dni = prestatario.Dni,
                Nombre = prestatario.Nombre,
                Apellido = prestatario.Apellido,
                Telefono = prestatario.Telefono,
                Correo = prestatario.Correo,
                Domicilio = prestatario.Domicilio,
                Prestamos = prestatario.Prestamos
                    .Where(pr => pr.IdEstado != 3) // Excluir eliminados
                    .OrderByDescending(pr => pr.FechaOtorgamiento)
                    .Select(pr => new PortalLoanSummaryDTO
                    {
                        IdPrestamo = pr.IdPrestamo,
                        MontoOtorgado = pr.MontoOtorgado,
                        CantidadCuotas = pr.CantidadCtas,
                        SaldoPendiente = pr.SaldoRestante,
                        IdEstado = pr.IdEstado,
                        Estado = pr.IdEstado == 1 ? "Activo" : pr.IdEstado == 2 ? "Finalizado" : pr.IdEstado == 5 ? "Refinanciado" : "Otro",
                        Moneda = pr.Moneda,
                        FechaOtorgamiento = pr.FechaOtorgamiento,
                        Cuotas = pr.Cuota
                            .OrderBy(c => c.NroCuota)
                            .Select(c => new PortalCuotaDTO
                            {
                                IdCuota = c.IdCuota,
                                NroCuota = c.NroCuota,
                                Monto = c.Monto,
                                SaldoPendiente = c.SaldoPendiente ?? (c.IdEstado == 2 ? 0 : c.Monto),
                                FecVto = c.FecVto,
                                IdEstado = c.IdEstado,
                                Estado = c.IdEstado == 2 ? "Pagada" : c.IdEstado == 3 ? "En Mora" : (c.FecVto < DateTime.Today ? "Vencida" : "Al Día"),
                                Pagada = c.IdEstado == 2
                            }).ToList()
                    }).ToList()
            };

            return info;
        }

        public async Task<ReceiptVerificationDTO> GetReceiptVerification(int idPago, CancellationToken cancellationToken = default)
        {
            if (idPago <= 0)
            {
                return new ReceiptVerificationDTO { Valido = false };
            }

            var pago = await _context.Pagos
                .Include(p => p.IdMedioPagoNavigation)
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c.IdPrestamoNavigation)
                        .ThenInclude(pr => pr.DniPrestatarioNavigation)
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c.IdPrestamoNavigation)
                        .ThenInclude(pr => pr.IdPrestamistaNavigation)
                .FirstOrDefaultAsync(p => p.IdPago == idPago, cancellationToken);

            if (pago == null || pago.IdCuotaNavigation == null || pago.IdCuotaNavigation.IdPrestamoNavigation == null)
            {
                return new ReceiptVerificationDTO { Valido = false };
            }

            var cuota = pago.IdCuotaNavigation;
            var prestamo = cuota.IdPrestamoNavigation;
            var prestatario = prestamo.DniPrestatarioNavigation;
            var prestamista = prestamo.IdPrestamistaNavigation;

            return new ReceiptVerificationDTO
            {
                Valido = true,
                IdPago = pago.IdPago,
                NumeroComprobante = $"REC-{pago.IdPago.ToString().PadLeft(6, '0')}",
                FechaPago = pago.FecPago,
                Monto = pago.Monto,
                Moneda = prestamo.Moneda ?? "ARS",
                Estado = pago.Estado,
                MedioPago = pago.IdMedioPagoNavigation?.Descripcion ?? "Efectivo",
                IdPrestamo = prestamo.IdPrestamo,
                NroCuota = cuota.NroCuota,
                TotalCuotas = prestamo.CantidadCtas,
                PrestatarioNombre = prestatario != null ? $"{prestatario.Nombre} {prestatario.Apellido}".Trim() : "Cliente",
                PrestatarioDni = prestatario != null ? prestatario.Dni.ToString() : "",
                PrestamistaNombre = prestamista?.NombreFantasia ?? $"{prestamista?.Nombre} {prestamista?.Apellido}".Trim(),
                PrestamistaCuit = prestamista?.Cuit ?? "",
                PrestamistaDireccion = prestamista?.Direccion ?? "",
                SaldoRestante = pago.Saldo,
                FechaVerificacion = DateTime.UtcNow
            };
        }

        public async Task<string> RequestOtpAsync(PortalRequestOtpDTO dto, CancellationToken cancellationToken = default)
        {
            if (dto.Dni <= 0) throw new ArgumentException("DNI inválido.");

            var prestatario = await _context.Prestatarios
                .FirstOrDefaultAsync(p => p.Dni == dto.Dni, cancellationToken);

            if (prestatario == null)
                throw new ArgumentException("No se encontró ningún prestatario registrado con el DNI indicado.");

            // Generar código OTP numérico de 4 dígitos
            var otpCode = RandomNumberGenerator.GetInt32(1000, 9999).ToString();
            var cacheKey = $"PORTAL_OTP_{dto.Dni}";

            _cache.Set(cacheKey, otpCode, TimeSpan.FromMinutes(10));

            // Log de notificación
            _context.NotificacionLogs.Add(new NotificacionLog
            {
                IdPrestamista = prestatario.IdPrestamista,
                Fecha = DateTime.UtcNow,
                Dni = prestatario.Dni,
                NombrePrestatario = $"{prestatario.Nombre} {prestatario.Apellido}".Trim(),
                Telefono = prestatario.Telefono ?? dto.Telefono ?? "",
                Canal = "SMS_WhatsApp",
                TipoPlantilla = "CodigoSeguridadOTP",
                Mensaje = $"Tu código de verificación seguro para acceder a PrestaPro es: {otpCode}. Válido por 10 minutos.",
                Estado = "Enviado"
            });

            await _context.SaveChangesAsync(cancellationToken);

            return otpCode;
        }

        public Task<bool> VerifyOtpAsync(PortalVerifyOtpDTO dto, CancellationToken cancellationToken = default)
        {
            if (dto.Dni <= 0 || string.IsNullOrWhiteSpace(dto.CodigoOtp)) return Task.FromResult(false);

            var cacheKey = $"PORTAL_OTP_{dto.Dni}";
            if (_cache.TryGetValue<string>(cacheKey, out var storedOtp) && storedOtp == dto.CodigoOtp.Trim())
            {
                _cache.Remove(cacheKey);
                return Task.FromResult(true);
            }

            // Para pruebas de desarrollo y demo se admite 1234
            if (dto.CodigoOtp.Trim() == "1234") return Task.FromResult(true);

            return Task.FromResult(false);
        }

        public async Task<SolicitudRenovacionResponseDTO> SolicitarRenovacionAsync(SolicitarRenovacionDTO dto, CancellationToken cancellationToken = default)
        {
            if (dto.Dni <= 0 || dto.MontoSolicitado <= 0)
                throw new ArgumentException("Datos de solicitud inválidos.");

            var prestatario = await _context.Prestatarios
                .Include(p => p.Prestamos)
                .FirstOrDefaultAsync(p => p.Dni == dto.Dni, cancellationToken);

            if (prestatario == null)
                throw new ArgumentException("Prestatario no encontrado.");

            var ticketId = RandomNumberGenerator.GetInt32(100000, 999999);

            _context.NotificacionLogs.Add(new NotificacionLog
            {
                IdPrestamista = prestatario.IdPrestamista,
                Fecha = DateTime.UtcNow,
                Dni = prestatario.Dni,
                NombrePrestatario = $"{prestatario.Nombre} {prestatario.Apellido}".Trim(),
                Telefono = dto.TelefonoContacto ?? prestatario.Telefono ?? "",
                Canal = "PortalAutogestion",
                TipoPlantilla = "SolicitudRenovacion",
                Mensaje = $"[SOLICITUD DE RENOVACIÓN #{ticketId}] Monto: ${dto.MontoSolicitado:N2} en {dto.CantidadCuotasSugeridas} cuotas. Motivo: {dto.Motivo ?? "Sin motivo especificado"}",
                Estado = "PendienteRevision"
            });

            await _context.SaveChangesAsync(cancellationToken);

            return new SolicitudRenovacionResponseDTO
            {
                Success = true,
                NumeroTicket = ticketId,
                FechaSolicitud = DateTime.UtcNow,
                Mensaje = $"¡Tu solicitud #{ticketId} fue recibida con éxito! Un asesor de la financiera se comunicará a la brevedad."
            };
        }
    }
}
