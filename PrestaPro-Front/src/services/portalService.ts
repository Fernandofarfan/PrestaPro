import api from '../lib/axios';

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
}

export const getBorrowerAccount = async (dni: number, telefono?: string): Promise<PortalBorrowerInfo> => {
  const response = await api.post<PortalBorrowerInfo>('/portal/login', { dni, telefono });
  return response.data;
};

export const verifyReceipt = async (idPago: number): Promise<any> => {
  const response = await api.get(`/portal/verify-receipt/${idPago}`);
  return response.data;
};
