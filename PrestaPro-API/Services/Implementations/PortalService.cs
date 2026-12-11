using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations
{
    public class PortalService : IPortalService
    {
        private const int MaxIntentosOtp = 5;
        private static readonly TimeSpan VigenciaOtp = TimeSpan.FromMinutes(10);

        private readonly PrestaProContext _context;
        private readonly IMemoryCache _cache;
        private readonly IEmailService? _emailService;
        private readonly ILogger<PortalService>? _logger;

        public PortalService(PrestaProContext context, IMemoryCache? cache = null, IEmailService? emailService = null, ILogger<PortalService>? logger = null)
        {
            _context = context;
            _cache = cache ?? new MemoryCache(new MemoryCacheOptions());
            _emailService = emailService;
            _logger = logger;
        }

        private sealed class OtpEntry
        {
            public string Codigo { get; init; } = string.Empty;
            public int Intentos;
        }

        private static string OtpCacheKey(int dni) => $"PORTAL_OTP_{dni}";

        public async Task<PortalBorrowerInfoDTO> LoginAsync(PortalLoginRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (request == null || request.Dni <= 0)
            {
                throw new ArgumentException("DNI inválido.");
            }

            if (!ValidarOtp(request.Dni, request.CodigoOtp))
            {
                throw new UnauthorizedAccessException("Código de verificación incorrecto o vencido. Solicite uno nuevo.");
            }

            var summary = await GetBorrowerAccountSummary(request.Dni, request.Telefono, cancellationToken);
            _cache.Remove(OtpCacheKey(request.Dni));
            return summary;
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

            ValidarTelefono(telefono, prestatario.Telefono);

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
                    .ThenInclude(c => c!.IdPrestamoNavigation)
                        .ThenInclude(pr => pr.DniPrestatarioNavigation)
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c!.IdPrestamoNavigation)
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

            // El endpoint es público (QR del comprobante): se enmascaran los datos personales del cliente.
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
                PrestatarioNombre = prestatario != null ? EnmascararNombre(prestatario.Nombre, prestatario.Apellido) : "Cliente",
                PrestatarioDni = prestatario != null ? EnmascararDni(prestatario.Dni) : "",
                PrestamistaNombre = prestamista?.NombreFantasia ?? $"{prestamista?.Nombre} {prestamista?.Apellido}".Trim(),
                PrestamistaCuit = prestamista?.Cuit ?? "",
                PrestamistaDireccion = prestamista?.Direccion ?? "",
                SaldoRestante = pago.Saldo,
                FechaVerificacion = DateTime.UtcNow
            };
        }

        public async Task<string> RequestOtpAsync(PortalRequestOtpDTO dto, CancellationToken cancellationToken = default)
        {
            if (dto == null || dto.Dni <= 0) throw new ArgumentException("DNI inválido.");

            var prestatario = await _context.Prestatarios
                .FirstOrDefaultAsync(p => p.Dni == dto.Dni, cancellationToken);

            if (prestatario == null)
                throw new ArgumentException("No se encontró ningún prestatario registrado con el DNI indicado.");

            ValidarTelefono(dto.Telefono, prestatario.Telefono);

            var otpCode = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            _cache.Set(OtpCacheKey(dto.Dni), new OtpEntry { Codigo = otpCode }, VigenciaOtp);

            var enviadoPorEmail = await EnviarOtpPorEmailAsync(prestatario, otpCode);

            _context.NotificacionLogs.Add(new NotificacionLog
            {
                IdPrestamista = prestatario.IdPrestamista,
                Fecha = DateTime.UtcNow,
                Dni = prestatario.Dni,
                NombrePrestatario = $"{prestatario.Nombre} {prestatario.Apellido}".Trim(),
                Telefono = prestatario.Telefono ?? dto.Telefono ?? "",
                Canal = enviadoPorEmail ? "Email" : "SMS_WhatsApp",
                TipoPlantilla = "CodigoSeguridadOTP",
                Mensaje = "Se generó un código de verificación de un solo uso para el portal de autogestión (válido por 10 minutos).",
                Estado = "Enviado"
            });

            await _context.SaveChangesAsync(cancellationToken);

            return otpCode;
        }

        public Task<bool> VerifyOtpAsync(PortalVerifyOtpDTO dto, CancellationToken cancellationToken = default)
        {
            if (dto == null || dto.Dni <= 0) return Task.FromResult(false);
            return Task.FromResult(ValidarOtp(dto.Dni, dto.CodigoOtp));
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
            var motivo = string.IsNullOrWhiteSpace(dto.Motivo) ? "Sin motivo especificado" : dto.Motivo.Trim();
            if (motivo.Length > 300) motivo = motivo[..300];

            _context.NotificacionLogs.Add(new NotificacionLog
            {
                IdPrestamista = prestatario.IdPrestamista,
                Fecha = DateTime.UtcNow,
                Dni = prestatario.Dni,
                NombrePrestatario = $"{prestatario.Nombre} {prestatario.Apellido}".Trim(),
                Telefono = Truncar(dto.TelefonoContacto ?? prestatario.Telefono ?? "", 30),
                Canal = "PortalAutogestion",
                TipoPlantilla = "SolicitudRenovacion",
                Mensaje = $"[SOLICITUD DE RENOVACIÓN #{ticketId}] Monto: ${dto.MontoSolicitado:N2} en {dto.CantidadCuotasSugeridas} cuotas. Motivo: {motivo}",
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

        private bool ValidarOtp(int dni, string? codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return false;

            var cacheKey = OtpCacheKey(dni);
            if (!_cache.TryGetValue<OtpEntry>(cacheKey, out var entry) || entry == null) return false;

            var esperado = Encoding.UTF8.GetBytes(entry.Codigo);
            var recibido = Encoding.UTF8.GetBytes(codigo.Trim());
            if (CryptographicOperations.FixedTimeEquals(esperado, recibido)) return true;

            if (Interlocked.Increment(ref entry.Intentos) >= MaxIntentosOtp)
            {
                _cache.Remove(cacheKey);
            }

            return false;
        }

        private static void ValidarTelefono(string? telefonoIngresado, string? telefonoRegistrado)
        {
            if (string.IsNullOrWhiteSpace(telefonoIngresado)) return;

            var registrado = SoloDigitos(telefonoRegistrado);
            if (registrado.Length < 6) return;

            var ingresado = SoloDigitos(telefonoIngresado);
            var largoComparado = Math.Min(8, registrado.Length);

            if (ingresado.Length < largoComparado || !ingresado.EndsWith(registrado[^largoComparado..], StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException("El número de teléfono ingresado no coincide con el registrado.");
            }
        }

        private async Task<bool> EnviarOtpPorEmailAsync(Prestatario prestatario, string otpCode)
        {
            if (_emailService == null || string.IsNullOrWhiteSpace(prestatario.Correo)) return false;

            try
            {
                await _emailService.SendEmailAsync(
                    prestatario.Correo,
                    "Tu código de acceso al portal de clientes",
                    $"<p>Hola {System.Net.WebUtility.HtmlEncode(prestatario.Nombre)},</p><p>Tu código de verificación es: <strong>{otpCode}</strong></p><p>Vence en 10 minutos. Si no lo solicitaste, ignorá este mensaje.</p>");
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "No se pudo enviar el código OTP por email al prestatario {Dni}", prestatario.Dni);
                return false;
            }
        }

        private static string SoloDigitos(string? valor) => new((valor ?? string.Empty).Where(char.IsDigit).ToArray());

        private static string Truncar(string valor, int largo) => valor.Length <= largo ? valor : valor[..largo];

        private static string EnmascararNombre(string? nombre, string? apellido)
        {
            var nombreVisible = string.IsNullOrWhiteSpace(nombre) ? "Cliente" : nombre.Trim();
            return string.IsNullOrWhiteSpace(apellido) ? nombreVisible : $"{nombreVisible} {char.ToUpperInvariant(apellido.Trim()[0])}.";
        }

        private static string EnmascararDni(int dni)
        {
            var texto = dni.ToString();
            return texto.Length <= 3 ? texto : new string('*', texto.Length - 3) + texto[^3..];
        }
    }
}
