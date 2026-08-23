import React, { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { 
  X, 
  Bell, 
  Send, 
  CheckCircle2, 
  AlertTriangle, 
  Clock, 
  MessageSquare, 
  Zap, 
  ExternalLink,
  RefreshCw
} from 'lucide-react';
import { 
  getNotificationSummary, 
  getNotificationPreview, 
  sendNotification, 
  dispatchAutomaticReminders 
} from '../../services/notificationService';
import { NotificationSummaryDTO, NotificationTemplatePreviewDTO } from '../../types';
import { useToast } from '../../context/ToastContext';

interface NotificationCenterModalProps {
  isOpen: boolean;
  onClose: () => void;
}

export const NotificationCenterModal: React.FC<NotificationCenterModalProps> = ({ isOpen, onClose }) => {
  const { showToast } = useToast();
  const queryClient = useQueryClient();

  const { data: summary, isLoading, refetch } = useQuery<NotificationSummaryDTO>({
    queryKey: ['notifications-summary'],
    queryFn: getNotificationSummary,
    enabled: isOpen,
  });

  const dispatchMutation = useMutation({
    mutationFn: dispatchAutomaticReminders,
    onSuccess: (res) => {
      showToast(res.message || 'Recordatorios programados exitosamente', 'success');
      refetch();
    },
    onError: () => {
      showToast('Error al despachar recordatorios', 'error');
    }
  });

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/70 backdrop-blur-xs animate-in fade-in duration-150">
      <div className="w-full max-w-2xl bg-surface border border-border rounded-2xl shadow-2xl overflow-hidden flex flex-col max-h-[85vh]">
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-border bg-surfaceHighlight/50">
          <div className="flex items-center space-x-3">
            <div className="p-2 rounded-xl bg-emerald-500/10 text-emerald-400">
              <Bell className="w-5 h-5" />
            </div>
            <div>
              <h3 className="text-base font-bold text-main">Centro de Notificaciones & Cobranza Omnicanal</h3>
              <p className="text-xs text-muted">Avisos automáticos de vencimiento y mora por WhatsApp</p>
            </div>
          </div>
          <button onClick={onClose} className="p-1.5 rounded-lg text-muted hover:text-main hover:bg-surfaceHighlight">
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Content */}
        <div className="overflow-y-auto p-6 space-y-6">
          {/* Summary Badges & Batch Dispatch */}
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div className="p-4 rounded-xl bg-blue-500/10 border border-blue-500/20 text-center">
              <span className="text-[11px] font-semibold text-blue-400 uppercase tracking-wider block">Vencen Hoy</span>
              <span className="text-2xl font-black text-blue-300 mt-1 block">
                {summary?.recordatoriosHoyPendientes || 0}
              </span>
              <span className="text-[10px] text-muted block">cuotas a cobrar hoy</span>
            </div>

            <div className="p-4 rounded-xl bg-rose-500/10 border border-rose-500/20 text-center">
              <span className="text-[11px] font-semibold text-rose-400 uppercase tracking-wider block">En Mora Activa</span>
              <span className="text-2xl font-black text-rose-300 mt-1 block">
                {summary?.avisosMoraPendientes || 0}
              </span>
              <span className="text-[10px] text-muted block">cuotas vencidas</span>
            </div>

            <div className="p-4 rounded-xl bg-emerald-500/10 border border-emerald-500/20 text-center">
              <span className="text-[11px] font-semibold text-emerald-400 uppercase tracking-wider block">Enviadas este Mes</span>
              <span className="text-2xl font-black text-emerald-300 mt-1 block">
                {summary?.totalNotificacionesEnviadasMes || 0}
              </span>
              <span className="text-[10px] text-muted block">mensajes entregados</span>
            </div>
          </div>

          {/* Quick Automation Trigger Banner */}
          <div className="p-4 rounded-2xl bg-gradient-to-r from-emerald-950/40 via-surfaceHighlight to-surfaceHighlight border border-emerald-500/30 flex flex-wrap items-center justify-between gap-3">
            <div className="space-y-0.5">
              <h4 className="text-sm font-bold text-main flex items-center space-x-1.5">
                <Zap className="w-4 h-4 text-emerald-400" />
                <span>Despachador Automático de Recordatorios</span>
              </h4>
              <p className="text-xs text-muted">
                Ejecuta el escaneo de cuotas del día y programa las alertas preventivas y de vencimiento de forma masiva.
              </p>
            </div>
            <button
              onClick={() => dispatchMutation.mutate()}
              disabled={dispatchMutation.isPending}
              className="flex items-center space-x-2 px-4 py-2.5 rounded-xl bg-emerald-600 hover:bg-emerald-500 text-white text-xs font-bold shadow-lg shadow-emerald-600/25 transition-all shrink-0"
            >
              {dispatchMutation.isPending ? (
                <RefreshCw className="w-4 h-4 animate-spin" />
              ) : (
                <Send className="w-4 h-4" />
              )}
              <span>Despachar Lote de Hoy</span>
            </button>
          </div>

          {/* Notification Logs Table */}
          <div className="space-y-2">
            <h4 className="text-xs font-bold uppercase tracking-wider text-main flex items-center space-x-1.5">
              <MessageSquare className="w-4 h-4 text-primary-400" />
              <span>Historial Reciente de Alertas y Envíos</span>
            </h4>

            <div className="rounded-xl border border-border overflow-hidden">
              <table className="w-full text-xs text-left">
                <thead className="bg-surfaceHighlight text-muted uppercase font-semibold">
                  <tr>
                    <th className="px-4 py-3">Cliente / DNI</th>
                    <th className="px-4 py-3">Canal</th>
                    <th className="px-4 py-3">Plantilla</th>
                    <th className="px-4 py-3">Estado</th>
                    <th className="px-4 py-3 text-right">Acción</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border">
                  {isLoading ? (
                    <tr>
                      <td colSpan={5} className="p-6 text-center text-muted">Cargando registros...</td>
                    </tr>
                  ) : !summary?.ultimasNotificaciones || summary.ultimasNotificaciones.length === 0 ? (
                    <tr>
                      <td colSpan={5} className="p-6 text-center text-muted">
                        No hay notificaciones enviadas recientemente.
                      </td>
                    </tr>
                  ) : (
                    summary.ultimasNotificaciones.map(n => (
                      <tr key={n.id} className="hover:bg-surfaceHighlight/30 transition-colors">
                        <td className="px-4 py-3">
                          <div className="font-semibold text-main">{n.nombrePrestatario}</div>
                          <div className="text-[10px] text-muted">DNI: {n.dni} • Tel: {n.telefono}</div>
                        </td>
                        <td className="px-4 py-3">
                          <span className="px-2 py-0.5 rounded-md bg-emerald-500/10 text-emerald-400 font-medium">
                            {n.canal}
                          </span>
                        </td>
                        <td className="px-4 py-3 text-main font-medium">{n.tipoPlantilla}</td>
                        <td className="px-4 py-3">
                          <span className={`px-2 py-0.5 rounded-full text-[10px] font-semibold ${
                            n.estado === 'Enviado'
                              ? 'bg-emerald-500/15 text-emerald-400'
                              : 'bg-blue-500/15 text-blue-400'
                          }`}>
                            {n.estado}
                          </span>
                        </td>
                        <td className="px-4 py-3 text-right">
                          {n.urlAccion ? (
                            <a
                              href={n.urlAccion}
                              target="_blank"
                              rel="noopener noreferrer"
                              className="inline-flex items-center space-x-1 px-2.5 py-1 rounded-lg bg-surfaceHighlight hover:bg-surfaceHighlight/80 text-primary-400 font-medium transition-colors"
                            >
                              <span>Abrir WhatsApp</span>
                              <ExternalLink className="w-3 h-3" />
                            </a>
                          ) : (
                            <span className="text-muted text-[10px]">Auto-procesado</span>
                          )}
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>

        {/* Footer */}
        <div className="flex items-center justify-end px-6 py-4 border-t border-border bg-surfaceHighlight/30">
          <button
            onClick={onClose}
            className="px-5 py-2 rounded-xl bg-surfaceHighlight hover:bg-surfaceHighlight/80 text-main text-xs font-semibold border border-border transition-colors"
          >
            Cerrar
          </button>
        </div>
      </div>
    </div>
  );
};
