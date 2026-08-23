import api from '../lib/axios';
import {
  GenerarCobroOnlineRequestDTO,
  GenerarCobroOnlineResponseDTO,
  WebhookProcessResultDTO
} from '../types';

export const generarCobroOnline = async (
  request: GenerarCobroOnlineRequestDTO
): Promise<GenerarCobroOnlineResponseDTO> => {
  const response = await api.post<GenerarCobroOnlineResponseDTO>('/webhooks/generar-cobro', request);
  return response.data;
};

export const simularPagoOnline = async (
  idCuota: number,
  monto: number,
  medioPago: string = 'MercadoPago',
  externalReference?: string
): Promise<WebhookProcessResultDTO> => {
  const response = await api.post<WebhookProcessResultDTO>('/webhooks/simular-pago', {
    idCuota,
    monto,
    medioPago,
    externalReference
  });
  return response.data;
};
