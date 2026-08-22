import api from '../lib/axios';

export interface GeneratePaymentLinkRequest {
  idCuota: number;
  idPrestamo: number;
  monto: number;
  moneda?: string;
}

export interface GeneratePaymentLinkResponse {
  preferenceId: string;
  checkoutUrl: string;
  qrData: string;
  externalReference: string;
  monto: number;
  moneda: string;
}

export const createPaymentPreference = async (data: GeneratePaymentLinkRequest): Promise<GeneratePaymentLinkResponse> => {
  const response = await api.post<GeneratePaymentLinkResponse>('/checkout/preference', data);
  return response.data;
};
