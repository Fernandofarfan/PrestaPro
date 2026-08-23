import api from '../lib/axios';

export interface RutaCobroItem {
  idCuota: number;
  idPrestamo: number;
  nroCuota: number;
  totalCuotas: number;
  montoCuota: number;
  saldoPendiente: number;
  fecVto: string;
  idEstadoCuota: number;
  dniPrestatario: number;
  nombrePrestatario: string;
  telefono?: string;
  domicilio?: string;
  frecuenciaPago: number;
  moneda: string;
  estaVencida: boolean;
}

export interface CobroExpressRequest {
  idCuota: number;
  monto: number;
  idMedioPago: number;
  observaciones?: string;
  latitud?: number;
  longitud?: number;
}

export interface CobroExpressResponse {
  success: boolean;
  mensaje: string;
  idPago: number;
  idCuota: number;
  montoPagado: number;
  saldoRestante: number;
  hashComprobante?: string;
}

export interface RegistrarVisitaFallidaRequest {
  idCuota: number;
  motivo: string;
  fechaPromesaPago?: string;
  observaciones?: string;
  latitud?: number;
  longitud?: number;
}

export const getHojaDeRuta = async (fecha?: string, frecuencia?: number): Promise<RutaCobroItem[]> => {
  const params = new URLSearchParams();
  if (fecha) params.append('fecha', fecha);
  if (frecuencia) params.append('frecuencia', frecuencia.toString());

  const response = await api.get<RutaCobroItem[]>(`/rutacobranza?${params.toString()}`);
  return response.data;
};

export const registrarCobroExpress = async (data: CobroExpressRequest): Promise<CobroExpressResponse> => {
  const response = await api.post<CobroExpressResponse>('/rutacobranza/cobro-express', data);
  return response.data;
};

export const registrarVisitaFallida = async (data: RegistrarVisitaFallidaRequest): Promise<{ success: boolean; message: string }> => {
  const response = await api.post<{ success: boolean; message: string }>('/rutacobranza/visita-fallida', data);
  return response.data;
};

