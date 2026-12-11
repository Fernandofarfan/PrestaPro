using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.Core;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations;

public class PagoOnlineService : IPagoOnlineService
{
    private readonly PrestaProContext _context;

    public PagoOnlineService(PrestaProContext context)
    {
        _context = context;
    }

    public async Task<GenerarCobroOnlineResponseDto> GenerarCobroOnlineAsync(int prestamistaId, GenerarCobroOnlineRequestDto request)
    {
        var cuota = await _context.Cuotas
            .FirstOrDefaultAsync(c => c.IdCuota == request.IdCuota);

        if (cuota == null)
            throw new ArgumentException("Cuota no encontrada");

        var prestamo = cuota.IdPrestamoNavigation ?? await _context.Prestamos
            .FirstOrDefaultAsync(p => p.IdPrestamo == cuota.IdPrestamo);

        if (prestamo == null || prestamo.IdPrestamista != prestamistaId)
            throw new UnauthorizedAccessException("No autorizado para cobrar esta cuota");

        var prestatario = prestamo.DniPrestatarioNavigation ?? await _context.Prestatarios
            .FirstOrDefaultAsync(p => p.Dni == prestamo.DniPrestatario && p.IdPrestamista == prestamo.IdPrestamista);
        var titular = prestatario != null ? $"{prestatario.Nombre} {prestatario.Apellido}".Trim() : "Prestatario";
        var monto = request.Monto > 0 ? request.Monto : (cuota.SaldoPendiente ?? cuota.Monto);

        var externalRef = $"EXT-C{cuota.IdCuota}-P{prestamo.IdPrestamo}-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
        var expiration = DateTime.UtcNow.AddHours(48);

        // Generar payload simulado de QR / Link de pago interoperable (estilo Mercado Pago / EMVco QR)
        var paymentLink = $"https://mpago.la/checkout/simulado/{externalRef}?monto={monto:F2}";
        var qrPayload = $"00020101021243650016com.mercadolibre0136{externalRef}520400005303032540{monto:F2}5802AR59{titular.Length:D2}{titular}6007Cordoba6304ABCD";

        return new GenerarCobroOnlineResponseDto
        {
            ExternalReference = externalRef,
            PaymentLink = paymentLink,
            QrCodeContent = qrPayload,
            Monto = monto,
            Titular = titular,
            FechaExpiracion = expiration
        };
    }

    public async Task<WebhookProcessResultDto> ProcesarPagoOnlineAsync(int idCuota, decimal monto, string medioPago, string? externalReference, int? tenantId = null)
    {
        if (monto <= 0)
        {
            return new WebhookProcessResultDto
            {
                Exitoso = false,
                IdCuota = idCuota,
                Mensaje = "El monto del pago debe ser mayor que cero."
            };
        }

        var cuota = await _context.Cuotas.FindAsync(idCuota);

        if (cuota == null)
        {
            return new WebhookProcessResultDto
            {
                Exitoso = false,
                Mensaje = $"No se encontró la cuota #{idCuota}"
            };
        }

        var prestamo = await _context.Prestamos.FindAsync(cuota.IdPrestamo);

        if (prestamo == null || (tenantId.HasValue && prestamo.IdPrestamista != tenantId.Value))
        {
            return new WebhookProcessResultDto
            {
                Exitoso = false,
                Mensaje = "Préstamo asociado no encontrado"
            };
        }

        var referencia = string.IsNullOrWhiteSpace(externalReference) ? null : ImputacionFinanciera.Truncar(externalReference.Trim(), 100);
        if (referencia != null)
        {
            var marcaReferencia = $"Ref: {referencia} |";
            var yaProcesado = await _context.Pagos.AnyAsync(p => p.IdCuota == idCuota && p.Observaciones != null && p.Observaciones.Contains(marcaReferencia));
            if (yaProcesado)
            {
                return new WebhookProcessResultDto
                {
                    Exitoso = true,
                    IdCuota = idCuota,
                    MontoCobrado = 0,
                    EstadoCuotaResultante = cuota.IdEstado == 2 ? "Saldada" : "Parcialmente Pagada",
                    Mensaje = "La notificación de pago ya había sido procesada previamente."
                };
            }
        }

        if (cuota.IdEstado == 2)
        {
            return new WebhookProcessResultDto
            {
                Exitoso = true,
                IdCuota = idCuota,
                Mensaje = "La cuota ya se encuentra totalmente saldada",
                MontoCobrado = 0,
                EstadoCuotaResultante = "Saldada"
            };
        }

        if (prestamo.IdEstado == 3)
        {
            return new WebhookProcessResultDto
            {
                Exitoso = false,
                IdCuota = idCuota,
                Mensaje = "No se pueden registrar pagos en un préstamo eliminado."
            };
        }

        var saldoActual = ImputacionFinanciera.SaldoCuota(cuota);
        var montoAplicado = Math.Min(monto, saldoActual);
        var excedente = monto - montoAplicado;
        var (interesImputado, capitalImputado) = ImputacionFinanciera.ImputarInteresYCapital(cuota, montoAplicado);
        var nuevoSaldoCuota = saldoActual - montoAplicado;

        cuota.SaldoPendiente = nuevoSaldoCuota;
        if (nuevoSaldoCuota == 0)
        {
            cuota.IdEstado = 2; // Saldada
        }

        // Buscar medio de pago por defecto (Transferencia o Efectivo)
        var medio = await _context.MediosDePagos.FirstOrDefaultAsync(m => m.Descripcion.ToLower().Contains("transferencia"))
                    ?? await _context.MediosDePagos.FirstOrDefaultAsync()
                    ?? new MediosDePago { IdMedioPago = 1 };

        var medioDescripcion = string.IsNullOrWhiteSpace(medioPago) ? "Pago Online" : ImputacionFinanciera.Truncar(medioPago.Trim(), 50);

        var nuevoPago = new Pago
        {
            IdCuota = cuota.IdCuota,
            FecPago = DateTime.Now,
            IdMedioPago = medio.IdMedioPago,
            Monto = monto,
            Saldo = nuevoSaldoCuota,
            Estado = ImputacionFinanciera.EstadoPagoAprobado,
            Descuento = 0,
            Recargo = 0,
            Cotizacion = 1,
            MontoInteres = interesImputado,
            MontoCapital = capitalImputado,
            SaldoAFavorGenerado = excedente,
            Observaciones = ImputacionFinanciera.Truncar($"Ref: {referencia ?? "N/A"} | Pago Online Automático ({medioDescripcion})", 255)
        };

        _context.Pagos.Add(nuevoPago);

        if (excedente > 0)
        {
            var prestatario = await _context.Prestatarios.FindAsync(prestamo.IdPrestamista, prestamo.DniPrestatario);
            if (prestatario != null)
            {
                prestatario.SaldoAFavor += excedente;
            }
        }

        // Actualizar saldo del préstamo (las cuotas ya rastreadas conservan los cambios en memoria)
        var cuotasPrestamo = await _context.Cuotas.Where(c => c.IdPrestamo == prestamo.IdPrestamo).ToListAsync();

        var totalSaldoRestante = cuotasPrestamo.Where(c => c.IdEstado != 2).Sum(c => c.SaldoPendiente ?? c.Monto);
        prestamo.SaldoRestante = totalSaldoRestante;
        if (totalSaldoRestante <= 0 && cuotasPrestamo.All(c => c.IdEstado == 2))
        {
            prestamo.IdEstado = 2; // Finalizado
        }

        // Registrar en Caja (vinculado por navegación para persistir todo en una única transacción)
        _context.CajaMovimientos.Add(new CajaMovimiento
        {
            IdPrestamista = prestamo.IdPrestamista,
            Fecha = DateTime.Today,
            Tipo = "Ingreso",
            Concepto = $"Cobro Online Cuota #{cuota.NroCuota} - Préstamo #{prestamo.IdPrestamo}",
            Monto = monto,
            MedioPago = medioDescripcion,
            IdPrestamo = prestamo.IdPrestamo,
            PagoNavigation = nuevoPago,
            Observaciones = ImputacionFinanciera.Truncar($"Conciliación automática por Pasarela/Webhook ({referencia ?? "N/A"})", 500),
            FechaCreacion = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        return new WebhookProcessResultDto
        {
            Exitoso = true,
            IdPago = nuevoPago.IdPago,
            IdCuota = cuota.IdCuota,
            MontoCobrado = monto,
            EstadoCuotaResultante = cuota.IdEstado == 2 ? "Saldada" : "Parcialmente Pagada",
            Mensaje = excedente > 0
                ? $"Pago procesado. El excedente de {excedente:N2} se acreditó como saldo a favor del cliente."
                : "Pago procesado y conciliado exitosamente en tiempo real"
        };
    }

    public Task<WebhookProcessResultDto> ProcesarWebhookMercadoPagoAsync(MercadoPagoWebhookPayload payload)
    {
        if (payload?.Data?.Id == null)
        {
            return Task.FromResult(new WebhookProcessResultDto
            {
                Exitoso = false,
                Mensaje = "Payload de webhook inválido o sin ID de pago"
            });
        }

        // En ambiente real aquí se consulta la API de Mercado Pago con el accessToken:
        // var mpPayment = await _mpClient.GetPaymentAsync(payload.Data.Id);
        // var idCuota = ExtractCuotaId(mpPayment.ExternalReference);

        return Task.FromResult(new WebhookProcessResultDto
        {
            Exitoso = true,
            Mensaje = $"Notificación IPN recibida para pago MP #{payload.Data.Id}"
        });
    }
}
