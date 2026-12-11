import api from '../lib/axios';
import type { ReceiptVerificationDTO } from '../types';

export interface PortalCuota {
  idCuota: number;
  nroCuota: number;
  monto: number;
  saldoPendiente: number;
  fecVto: string;
  idEstado: number;
  estado: string;
  pagada: boolean;
}

export interface PortalLoan {
  idPrestamo: number;
  idPrestamista: number;
  financiera: string;
  montoOtorgado: number;
  cantidadCuotas: number;
  saldoPendiente: number;
  idEstado: number;
  estado: string;
  moneda: string;
  fechaOtorgamiento: string;
  cuotas: PortalCuota[];
}

export interface PortalBorrowerInfo {
  dni: number;
  nombre: string;
  apellido: string;
  telefono?: string;
  correo?: string;
  domicilio?: string;
  prestamos: PortalLoan[];
  tokenSesion?: string;
  financieras?: { idPrestamista: number; nombre: string }[];
}

export interface SolicitarRenovacionRequest {
  dni: number;
  idPrestamista?: number;
  tokenSesion?: string;
  montoSolicitado: number;
  cantidadCuotasSugeridas: number;
  motivo?: string;
  telefonoContacto?: string;
}

export interface SolicitudRenovacionResponse {
  success: boolean;
  mensaje: string;
  numeroTicket: number;
  fechaSolicitud: string;
}

export const getBorrowerAccount = async (dni: number, telefono?: string, codigoOtp?: string): Promise<PortalBorrowerInfo> => {
  const response = await api.post<PortalBorrowerInfo>('/portal/login', { dni, telefono, codigoOtp });
  return response.data;
};

export const requestOtp = async (dni: number, telefono?: string): Promise<{ message: string; demoOtp?: string }> => {
  const response = await api.post('/portal/request-otp', { dni, telefono });
  return response.data;
};

export const verifyOtp = async (dni: number, codigoOtp: string): Promise<boolean> => {
  const response = await api.post('/portal/verify-otp', { dni, codigoOtp });
  return response.data.valid;
};

export const solicitarRenovacionCredito = async (dto: SolicitarRenovacionRequest): Promise<SolicitudRenovacionResponse> => {
  const response = await api.post<SolicitudRenovacionResponse>('/portal/solicitar-renovacion', dto);
  return response.data;
};

export const verifyReceipt = async (idPago: number): Promise<ReceiptVerificationDTO> => {
  const response = await api.get<ReceiptVerificationDTO>(`/portal/verify-receipt/${idPago}`);
  return response.data;
};
