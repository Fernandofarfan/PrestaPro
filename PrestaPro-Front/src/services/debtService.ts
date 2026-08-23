import api from '../lib/axios';

export interface EntidadDeuda {
  entidad: string;
  situacion: number;
  monto: number;
  diasAtraso: number;
}

export interface DeudaResponse {
  cuit: number;
  deudas: EntidadDeuda[];
}

export const getDebtsByCuit = async (cuit: number): Promise<DeudaResponse> => {
  const response = await api.get<DeudaResponse>(`/debts/${cuit}`);
  return response.data;
};
