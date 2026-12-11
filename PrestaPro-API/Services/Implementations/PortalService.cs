using System;
using System.Collections.Generic;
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
    /// <summary>
    /// Portal de autogestión. Un mismo DNI puede ser cliente de varias empresas: para que nadie vea créditos de otra
    /// empresa cargando un contacto propio, cada código OTP se envía a un canal (email) y sólo habilita las empresas
    /// cuyo registro del cliente tiene ese mismo canal.
    /// </summary>
    public class PortalService : IPortalService
    {
        private const int MaxIntentosOtp = 5;
        private static readonly TimeSpan VigenciaOtp = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan VigenciaSesion = TimeSpan.FromMinutes(30);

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

        private sealed record CodigoCanal(string Codigo, int[] Empresas);

        private sealed class OtpEntry
        {
            public List<CodigoCanal> Codigos { get; } = new();
            public int Intentos;
        }

        private sealed record SesionPortal(int Dni, int[] Empresas);

        private static string OtpCacheKey(int dni) => $"PORTAL_OTP_{dni}";

        private static string SesionCacheKey(string token) => $"PORTAL_SESION_{token}";

        public async Task<PortalBorrowerInfoDTO> LoginAsync(PortalLoginRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (request == null || request.Dni <= 0)
            {
                throw new ArgumentException("DNI inválido.");
            }

            var empresas = ValidarOtp(request.Dni, request.CodigoOtp)
                ?? throw new UnauthorizedAccessException("Código de verificación incorrecto o vencido. Solicite uno nuevo.");

            var resumen = await ConstruirResumenAsync(request.Dni, empresas, request.Telefono, cancellationToken);
            _cache.Remove(OtpCacheKey(request.Dni));

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _cache.Set(SesionCacheKey(token), new SesionPortal(request.Dni, empresas), VigenciaSesion);
            resumen.TokenSesion = token;
            return resumen;
        }

        public Task<PortalBorrowerInfoDTO> GetBorrowerAccountSummary(int dni, string? telefono = null, CancellationToken cancellationToken = default)
            => ConstruirResumenAsync(dni, null, telefono, cancellationToken);

        private async Task<PortalBorrowerInfoDTO> ConstruirResumenAsync(int dni, IReadOnlyCollection<int>? empresas, string? telefono, CancellationToken cancellationToken)
        {
            if (dni <= 0)
            {
                throw new ArgumentException("DNI inválido.");
            }

            var consulta = _context.Prestatarios
                .IgnoreQueryFilters()
                .Include(p => p.Prestamos)
                    .ThenInclude(pr => pr.Cuota)
                .Include(p => p.Prestamos)
                    .ThenInclude(pr => pr.IdPrestamistaNavigation)
                .Where(p => p.Dni == dni);
            if (empresas != null)
            {
                consulta = consulta.Where(p => empresas.Contains(p.IdPrestamista));
            }

            var registros = await consulta.OrderBy(p => p.IdPrestamista).ToListAsync(cancellationToken);
            if (registros.Count == 0)
            {
                throw new ArgumentException("No se encontró ningún cliente registrado con el DNI indicado.");
            }

            registros = FiltrarPorTelefono(registros, telefono);
            var principal = registros[0];
            var idsEmpresas = registros.Select(r => r.IdPrestamista).Distinct().ToList();
            var financieras = await _context.Prestamistas
                .IgnoreQueryFilters()
                .Where(p => idsEmpresas.Contains(p.Id))
                .ToListAsync(cancellationToken);

            return new PortalBorrowerInfoDTO
            {
                Dni = dni,
                Nombre = principal.Nombre,
                Apellido = principal.Apellido,
                Telefono = principal.Telefono,
                Correo = principal.Correo,
                Domicilio = principal.Domicilio,
                Financieras = financieras
                    .Select(f => new PortalFinancieraDTO { IdPrestamista = f.Id, Nombre = NombreFinanciera(f) })
                    .OrderBy(f => f.Nombre)
                    .ToList(),
                Prestamos = registros
                    .SelectMany(r => r.Prestamos)
                    .Where(pr => pr.IdEstado != 3) // Excluir eliminados
                    .OrderByDescending(pr => pr.FechaOtorgamiento)
                    .Select(pr => new PortalLoanSummaryDTO
                    {
                        IdPrestamo = pr.IdPrestamo,
                        IdPrestamista = pr.IdPrestamista,
                        Financiera = NombreFinanciera(pr.IdPrestamistaNavigation),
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

        public async Task<string?> RequestOtpAsync(PortalRequestOtpDTO dto, bool modoDemo = false, CancellationToken cancellationToken = default)
        {
            if (dto == null || dto.Dni <= 0) throw new ArgumentException("DNI inválido.");

            var registros = await _context.Prestatarios
                .IgnoreQueryFilters()
                .Where(p => p.Dni == dto.Dni)
                .OrderBy(p => p.IdPrestamista)
                .ToListAsync(cancellationToken);

            if (registros.Count == 0)
                throw new ArgumentException("No se encontró ningún prestatario registrado con el DNI indicado.");

            registros = FiltrarPorTelefono(registros, dto.Telefono);

            var entrada = new OtpEntry();
            string? codigoDemo = null;
            if (modoDemo)
            {
                codigoDemo = GenerarCodigoUnico(entrada);
                entrada.Codigos.Add(new CodigoCanal(codigoDemo, registros.Select(r => r.IdPrestamista).ToArray()));
            }

            foreach (var canal in registros.Where(r => !string.IsNullOrWhiteSpace(r.Correo)).GroupBy(r => r.Correo!.Trim().ToLowerInvariant()))
            {
                var codigo = GenerarCodigoUnico(entrada);
                entrada.Codigos.Add(new CodigoCanal(codigo, canal.Select(r => r.IdPrestamista).ToArray()));
                await EnviarOtpPorEmailAsync(canal.First(), codigo);
            }

            _cache.Set(OtpCacheKey(dto.Dni), entrada, VigenciaOtp);

            foreach (var registro in registros)
            {
                _context.NotificacionLogs.Add(new NotificacionLog
                {
                    IdPrestamista = registro.IdPrestamista,
                    Fecha = DateTime.UtcNow,
                    Dni = registro.Dni,
                    NombrePrestatario = $"{registro.Nombre} {registro.Apellido}".Trim(),
                    Telefono = registro.Telefono ?? dto.Telefono ?? "",
                    Canal = string.IsNullOrWhiteSpace(registro.Correo) ? "SMS_WhatsApp" : "Email",
                    TipoPlantilla = "CodigoSeguridadOTP",
                    Mensaje = "Se generó un código de verificación de un solo uso para el portal de autogestión (válido por 10 minutos).",
                    Estado = "Enviado"
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            return codigoDemo;
        }

        public Task<bool> VerifyOtpAsync(PortalVerifyOtpDTO dto, CancellationToken cancellationToken = default)
        {
            if (dto == null || dto.Dni <= 0) return Task.FromResult(false);
            return Task.FromResult(ValidarOtp(dto.Dni, dto.CodigoOtp) != null);
        }

        public async Task<SolicitudRenovacionResponseDTO> SolicitarRenovacionAsync(SolicitarRenovacionDTO dto, CancellationToken cancellationToken = default)
        {
            if (dto.Dni <= 0 || dto.MontoSolicitado <= 0)
                throw new ArgumentException("Datos de solicitud inválidos.");

            if (string.IsNullOrWhiteSpace(dto.TokenSesion) ||
                !_cache.TryGetValue<SesionPortal>(SesionCacheKey(dto.TokenSesion), out var sesion) ||
                sesion == null || sesion.Dni != dto.Dni)
            {
                throw new UnauthorizedAccessException("La sesión del portal venció. Ingrese nuevamente con su código de verificación.");
            }

            int empresa;
            if (dto.IdPrestamista is int elegida)
            {
                if (!sesion.Empresas.Contains(elegida))
                    throw new UnauthorizedAccessException("No tiene una cuenta habilitada con la financiera seleccionada.");
                empresa = elegida;
            }
            else if (sesion.Empresas.Length == 1)
            {
                empresa = sesion.Empresas[0];
            }
            else
            {
                throw new ArgumentException("Seleccione la financiera a la que desea enviar la solicitud.");
            }

            var prestatario = await _context.Prestatarios
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.Dni == dto.Dni && p.IdPrestamista == empresa, cancellationToken)
                ?? throw new ArgumentException("Prestatario no encontrado.");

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

        private int[]? ValidarOtp(int dni, string? codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return null;

            var cacheKey = OtpCacheKey(dni);
            if (!_cache.TryGetValue<OtpEntry>(cacheKey, out var entry) || entry == null) return null;

            var recibido = Encoding.UTF8.GetBytes(codigo.Trim());
            foreach (var canal in entry.Codigos)
            {
                if (CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(canal.Codigo), recibido)) return canal.Empresas;
            }

            if (Interlocked.Increment(ref entry.Intentos) >= MaxIntentosOtp)
            {
                _cache.Remove(cacheKey);
            }

            return null;
        }

        private static string GenerarCodigoUnico(OtpEntry entrada)
        {
            string codigo;
            do
            {
                codigo = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            } while (entrada.Codigos.Any(c => c.Codigo == codigo));
            return codigo;
        }

        private static List<Prestatario> FiltrarPorTelefono(List<Prestatario> registros, string? telefonoIngresado)
        {
            if (string.IsNullOrWhiteSpace(telefonoIngresado)) return registros;

            var coincidentes = registros.Where(r => TelefonoCoincide(telefonoIngresado, r.Telefono)).ToList();
            if (coincidentes.Count == 0)
                throw new UnauthorizedAccessException("El número de teléfono ingresado no coincide con el registrado.");
            return coincidentes;
        }

        private static bool TelefonoCoincide(string telefonoIngresado, string? telefonoRegistrado)
        {
            var registrado = SoloDigitos(telefonoRegistrado);
            if (registrado.Length < 6) return true;

            var ingresado = SoloDigitos(telefonoIngresado);
            var largoComparado = Math.Min(8, registrado.Length);
            return ingresado.Length >= largoComparado && ingresado.EndsWith(registrado[^largoComparado..], StringComparison.Ordinal);
        }

        private static string NombreFinanciera(Prestamista? prestamista) =>
            prestamista == null ? "Financiera"
            : !string.IsNullOrWhiteSpace(prestamista.NombreFantasia) ? prestamista.NombreFantasia
            : $"{prestamista.Nombre} {prestamista.Apellido}".Trim();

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
