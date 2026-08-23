import api from '../lib/axios';
import {
  NotificationSummaryDTO,
  NotificationItemDTO,
  NotificationTemplatePreviewDTO,
  SendNotificationRequestDTO
} from '../types';

export const getNotificationSummary = async (): Promise<NotificationSummaryDTO> => {
  const response = await api.get<NotificationSummaryDTO>('/notifications/summary');
  return response.data;
};

export const getNotificationPreview = async (
  dni: number,
  tipoPlantilla: string = 'VencimientoHoy',
  idCuota?: number
): Promise<NotificationTemplatePreviewDTO> => {
  const params: Record<string, string | number> = { dni, tipoPlantilla };
  if (idCuota) params.idCuota = idCuota;
  const response = await api.get<NotificationTemplatePreviewDTO>('/notifications/preview', { params });
  return response.data;
};

export const sendNotification = async (request: SendNotificationRequestDTO): Promise<NotificationItemDTO> => {
  const response = await api.post<NotificationItemDTO>('/notifications/send', request);
  return response.data;
};

export const dispatchAutomaticReminders = async (): Promise<{ message: string }> => {
  const response = await api.post<{ message: string }>('/notifications/dispatch-automatic');
  return response.data;
};
