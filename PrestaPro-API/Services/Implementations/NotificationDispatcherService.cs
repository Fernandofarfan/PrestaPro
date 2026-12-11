using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Services.Interfaces;

namespace PrestaPro.Services.Implementations;

public class NotificationDispatcherService : INotificationDispatcherService
{
    private readonly PrestaProContext _context;

    public NotificationDispatcherService(PrestaProContext context)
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

        var logs = await _context.NotificacionLogs
            .Where(n => n.IdPrestamista == prestamistaId)
            .OrderByDescending(n => n.Fecha)
            .Take(20)
            .Select(n => new NotificationItemDto
            {
                Id = n.Id.ToString(),
                Fecha = n.Fecha,
                Dni = n.Dni,
                NombrePrestatario = n.NombrePrestatario,
                Telefono = n.Telefono,
                Canal = n.Canal,
                TipoPlantilla = n.TipoPlantilla,
                Mensaje = n.Mensaje,
                Estado = n.Estado,
                UrlAccion = n.UrlAccion
            })
            .ToListAsync();

        var totalMes = await _context.NotificacionLogs
            .Where(n => n.IdPrestamista == prestamistaId && n.Fecha.Month == hoy.Month && n.Fecha.Year == hoy.Year)
            .CountAsync();

        return new NotificationSummaryDto
        {
            RecordatoriosHoyPendientes = cuotasVencenHoy,
            AvisosMoraPendientes = cuotasEnMora,
            TotalNotificacionesEnviadasMes = totalMes,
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
        var nombreEmpresa = !string.IsNullOrWhiteSpace(prestamista?.NombreFantasia)
            ? prestamista.NombreFantasia
            : prestamista != null ? $"{prestamista.Nombre} {prestamista.Apellido}".Trim() : "PrestaPro";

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

        var telefonoRaw = prestatario.Telefono?.Trim() ?? "";
        var telefonoDigits = new string(telefonoRaw.Where(char.IsDigit).ToArray());

        // Si ya tiene código de país (más de 10 dígitos), se respeta; si tiene 10 dígitos (formato estándar móvil), se añade prefijo móvil
        if (telefonoDigits.Length == 10)
        {
            telefonoDigits = "549" + telefonoDigits;
        }

        var waUrl = $"https://wa.me/{telefonoDigits}?text={WebUtility.UrlEncode(mensaje)}";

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
        var prestatario = await _context.Prestatarios.FirstOrDefaultAsync(p => p.Dni == request.Dni && p.IdPrestamista == prestamistaId);

        var logEntity = new NotificacionLog
        {
            IdPrestamista = prestamistaId,
            Fecha = DateTime.UtcNow,
            Dni = request.Dni,
            NombrePrestatario = prestatario != null ? $"{prestatario.Nombre} {prestatario.Apellido}".Trim() : "Cliente",
            Telefono = prestatario?.Telefono ?? "",
            Canal = request.Canal ?? "WhatsApp",
            TipoPlantilla = request.TipoPlantilla,
            Mensaje = !string.IsNullOrWhiteSpace(request.MensajePersonalizado) ? request.MensajePersonalizado : preview.ContenidoGenerado,
            Estado = "Enviado",
            UrlAccion = preview.UrlWhatsApp
        };

        _context.NotificacionLogs.Add(logEntity);
        await _context.SaveChangesAsync();

        return new NotificationItemDto
        {
            Id = logEntity.Id.ToString(),
            Fecha = logEntity.Fecha,
            Dni = logEntity.Dni,
            NombrePrestatario = logEntity.NombrePrestatario,
            Telefono = logEntity.Telefono,
            Canal = logEntity.Canal,
            TipoPlantilla = logEntity.TipoPlantilla,
            Mensaje = logEntity.Mensaje,
            Estado = logEntity.Estado,
            UrlAccion = logEntity.UrlAccion
        };
    }

    public async Task<int> DispatchAutomaticRemindersAsync(int prestamistaId)
    {
        var hoy = DateTime.Today;
        var inicioDiaUtc = DateTime.UtcNow.Date;
        var cuotasHoy = await _context.Cuotas
            .Include(c => c.IdPrestamoNavigation)
            .ThenInclude(p => p.DniPrestatarioNavigation)
            .Where(c => c.IdPrestamoNavigation.IdPrestamista == prestamistaId &&
                        c.IdPrestamoNavigation.IdEstado == 1 &&
                        c.IdEstado == 1 &&
                        c.FecVto.Date == hoy)
            .ToListAsync();

        var dnisYaNotificados = (await _context.NotificacionLogs
            .Where(n => n.IdPrestamista == prestamistaId && n.TipoPlantilla == "VencimientoHoy" && n.Fecha >= inicioDiaUtc)
            .Select(n => n.Dni)
            .ToListAsync()).ToHashSet();

        int count = 0;
        foreach (var c in cuotasHoy)
        {
            var p = c.IdPrestamoNavigation.DniPrestatarioNavigation;
            if (p != null && dnisYaNotificados.Add(p.Dni))
            {
                var logEntity = new NotificacionLog
                {
                    IdPrestamista = c.IdPrestamoNavigation.IdPrestamista,
                    Fecha = DateTime.UtcNow,
                    Dni = p.Dni,
                    NombrePrestatario = $"{p.Nombre} {p.Apellido}".Trim(),
                    Telefono = p.Telefono ?? "",
                    Canal = "WhatsApp",
                    TipoPlantilla = "VencimientoHoy",
                    Mensaje = $"Recordatorio automático de cuota #{c.NroCuota} de ${c.Monto:N2}",
                    Estado = "Programado"
                };
                _context.NotificacionLogs.Add(logEntity);
                count++;
            }
        }

        if (count > 0)
        {
            await _context.SaveChangesAsync();
        }

        return count;
    }
}
