import api from '../lib/axios';
import { ResumenCajaDTO, CajaMovimientoDTO, NuevoMovimientoCajaDTO } from '../types';

export const getResumenCaja = async (fecha?: string): Promise<ResumenCajaDTO> => {
  const params = fecha ? { fecha } : {};
  const response = await api.get<ResumenCajaDTO>('/caja/resumen', { params });
  return response.data;
};

export const getMovimientosCaja = async (desde?: string, hasta?: string, tipo?: string): Promise<CajaMovimientoDTO[]> => {
  const params: Record<string, string> = {};
  if (desde) params.desde = desde;
  if (hasta) params.hasta = hasta;
  if (tipo && tipo !== 'Todos') params.tipo = tipo;

  const response = await api.get<CajaMovimientoDTO[]>('/caja/movimientos', { params });
  return response.data;
};

export const crearMovimientoCaja = async (dto: NuevoMovimientoCajaDTO): Promise<CajaMovimientoDTO> => {
  const response = await api.post<CajaMovimientoDTO>('/caja/movimientos', dto);
  return response.data;
};

export const eliminarMovimientoCaja = async (id: number): Promise<void> => {
  await api.delete(`/caja/movimientos/${id}`);
};

export const transferirCajas = async (dto: { cuentaOrigen: string; cuentaDestino: string; monto: number; observaciones?: string }): Promise<void> => {
  await api.post('/caja/transferencia', dto);
};
