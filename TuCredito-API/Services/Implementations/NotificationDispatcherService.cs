using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TuCredito.DTOs;
using TuCredito.Models;
using TuCredito.Services.Interfaces;

namespace TuCredito.Services.Implementations;

public class NotificationDispatcherService : INotificationDispatcherService
{
    private readonly TuCreditoContext _context;
    private static readonly List<NotificationItemDto> _inMemoryNotificationLogs = new();

    public NotificationDispatcherService(TuCreditoContext context)
    {
        _context = context;
    }

    public async Task<NotificationSummaryDto> GetNotificationSummaryAsync(int prestamistaId)
    {
        var hoy = DateTime.Today;
        var cuotasVencenHoy = await _context.Cuotas
            .Include(c => c.IdPrestamoNavigation)
            .Where(c => c.IdPrestamoNavigation.IdPrestamista == prestamistaId &&
                        c.IdPrestamoNavigation.IdEstado == 1 &&
                        c.IdEstado == 1 &&
                        c.FecVto.Date == hoy)
            .CountAsync();

        var cuotasEnMora = await _context.Cuotas
            .Include(c => c.IdPrestamoNavigation)
            .Where(c => c.IdPrestamoNavigation.IdPrestamista == prestamistaId &&
                        c.IdPrestamoNavigation.IdEstado == 1 &&
                        c.IdEstado != 2 &&
                        c.FecVto.Date < hoy)
            .CountAsync();

        var logs = _inMemoryNotificationLogs
            .OrderByDescending(n => n.Fecha)
            .Take(20)
            .ToList();

        return new NotificationSummaryDto
        {
            RecordatoriosHoyPendientes = cuotasVencenHoy,
            AvisosMoraPendientes = cuotasEnMora,
            TotalNotificacionesEnviadasMes = _inMemoryNotificationLogs.Count(n => n.Fecha.Month == hoy.Month),
            UltimasNotificaciones = logs
        };
    }

    public async Task<NotificationTemplatePreviewDto> GetTemplatePreviewAsync(int prestamistaId, int dni, string tipoPlantilla, int? idCuota)
    {
        var prestatario = await _context.Prestatarios
            .FirstOrDefaultAsync(p => p.Dni == dni && p.IdPrestamista == prestamistaId);

        if (prestatario == null)
            throw new ArgumentException("Prestatario no encontrado");

        Cuota? cuota = null;
        if (idCuota.HasValue)
        {
            cuota = await _context.Cuotas
                .Include(c => c.IdPrestamoNavigation)
                .FirstOrDefaultAsync(c => c.IdCuota == idCuota.Value);
        }
        else
        {
            cuota = await _context.Cuotas
                .Include(c => c.IdPrestamoNavigation)
                .Where(c => c.IdPrestamoNavigation.DniPrestatario == dni && c.IdEstado != 2)
                .OrderBy(c => c.FecVto)
                .FirstOrDefaultAsync();
        }

        var nombre = $"{prestatario.Nombre} {prestatario.Apellido}".Trim();
        var monto = cuota?.SaldoPendiente ?? cuota?.Monto ?? 0m;
        var nroCuota = cuota?.NroCuota ?? 1;
        var fecVto = cuota?.FecVto.ToString("dd/MM/yyyy") ?? DateTime.Today.ToString("dd/MM/yyyy");
        var diasAtraso = cuota != null && cuota.FecVto < DateTime.Today ? (DateTime.Today - cuota.FecVto).Days : 0;
        var prestamista = await _context.Prestamistas.FindAsync(prestamistaId);
        var nombreEmpresa = prestamista != null ? $"{prestamista.Nombre} {prestamista.Apellido}".Trim() : "PrestaPro";

        string mensaje;
        string titulo;

        switch (tipoPlantilla.ToLower())
        {
            case "preventivo":
                titulo = "Aviso Preventivo de Vencimiento";
                mensaje = $"👋 Hola {nombre}, te recordamos desde *{nombreEmpresa}* que tu cuota N° {nroCuota} por *${monto:N2}* vence el próximo *{fecVto}*. Podes abonarla por transferencia o solicitar tu link de pago.";
                break;

            case "mora1":
            case "mora":
                titulo = "Aviso de Cuota Vencida";
                mensaje = $"⚠️ Estimado/a {nombre}, registramos que tu cuota N° {nroCuota} por *${monto:N2}* venció el *{fecVto}* ({diasAtraso} días de atraso). Por favor regularizá tu saldo para evitar recargos punitorios.";
                break;

            case "mora7":
            case "urgente":
                titulo = "Aviso Urgente de Deuda";
                mensaje = $"🚨 *AVISO URGENTE* - {nombre}: Tu crédito presenta un atraso de *{diasAtraso} días* con un saldo de *${monto:N2}*. Comunicate a la brevedad para coordinar un plan de pago y evitar reporte crediticio.";
                break;

            case "recibopago":
                titulo = "Confirmación de Pago y Recibo";
                mensaje = $"✅ ¡Muchas gracias {nombre}! Confirmamos la recepción de tu pago por *${monto:N2}* para la cuota N° {nroCuota}. Tu estado de cuenta ha sido actualizado correctamente.";
                break;

            case "vencimientohoy":
            default:
                titulo = "Vencimiento Hoy";
                mensaje = $"📅 Hola {nombre}, te recordamos que hoy vence tu cuota N° {nroCuota} por *${monto:N2}*. Podes transferir y enviar el comprobante o solicitar tu código QR de pago.";
                break;
        }

        var telefono = prestatario.Telefono?.Replace("-", "").Replace(" ", "").Replace("+", "") ?? "";
        if (!telefono.StartsWith("549") && !telefono.StartsWith("54") && telefono.Length == 10)
        {
            telefono = "549" + telefono;
        }

        var waUrl = $"https://wa.me/{telefono}?text={WebUtility.UrlEncode(mensaje)}";

        return new NotificationTemplatePreviewDto
        {
            TipoPlantilla = tipoPlantilla,
            Titulo = titulo,
            ContenidoGenerado = mensaje,
            UrlWhatsApp = waUrl
        };
    }

    public async Task<NotificationItemDto> SendNotificationAsync(int prestamistaId, SendNotificationRequestDto request)
    {
        var preview = await GetTemplatePreviewAsync(prestamistaId, request.Dni, request.TipoPlantilla, request.IdCuota);
        var prestatario = await _context.Prestatarios.FirstOrDefaultAsync(p => p.Dni == request.Dni);

        var item = new NotificationItemDto
        {
            Id = Guid.NewGuid().ToString(),
            Fecha = DateTime.UtcNow,
            Dni = request.Dni,
            NombrePrestatario = prestatario != null ? $"{prestatario.Nombre} {prestatario.Apellido}" : "Cliente",
            Telefono = prestatario?.Telefono ?? "",
            Canal = request.Canal,
            TipoPlantilla = request.TipoPlantilla,
            Mensaje = !string.IsNullOrWhiteSpace(request.MensajePersonalizado) ? request.MensajePersonalizado : preview.ContenidoGenerado,
            Estado = "Enviado",
            UrlAccion = preview.UrlWhatsApp
        };

        _inMemoryNotificationLogs.Insert(0, item);
        return item;
    }

    public async Task<int> DispatchAutomaticRemindersAsync()
    {
        var hoy = DateTime.Today;
        var cuotasHoy = await _context.Cuotas
            .Include(c => c.IdPrestamoNavigation)
            .ThenInclude(p => p.DniPrestatarioNavigation)
            .Where(c => c.IdPrestamoNavigation.IdEstado == 1 &&
                        c.IdEstado == 1 &&
                        c.FecVto.Date == hoy)
            .ToListAsync();

        int count = 0;
        foreach (var c in cuotasHoy)
        {
            var p = c.IdPrestamoNavigation.DniPrestatarioNavigation;
            if (p != null)
            {
                var item = new NotificationItemDto
                {
                    Id = Guid.NewGuid().ToString(),
                    Fecha = DateTime.UtcNow,
                    Dni = p.Dni,
                    NombrePrestatario = $"{p.Nombre} {p.Apellido}",
                    Telefono = p.Telefono ?? "",
                    Canal = "WhatsApp",
                    TipoPlantilla = "VencimientoHoy",
                    Mensaje = $"Recordatorio automático de cuota #{c.NroCuota} de ${c.Monto:N2}",
                    Estado = "Programado"
                };
                _inMemoryNotificationLogs.Insert(0, item);
                count++;
            }
        }
        return count;
    }
}
