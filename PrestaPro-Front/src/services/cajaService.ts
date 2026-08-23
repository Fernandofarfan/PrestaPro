import api from '../lib/axios';
import { ResumenCajaDTO, CajaMovimientoDTO, NuevoMovimientoCajaDTO, CierreCajaRequestDTO, CierreCajaResponseDTO } from '../types';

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

export const ejecutarCierreCaja = async (dto: CierreCajaRequestDTO): Promise<CierreCajaResponseDTO> => {
  const response = await api.post<CierreCajaResponseDTO>('/caja/cierre', dto);
  return response.data;
};

export const getHistorialCierres = async (): Promise<CierreCajaResponseDTO[]> => {
  const response = await api.get<CierreCajaResponseDTO[]>('/caja/cierres');
  return response.data;
};

export const getRendicionCobradores = async (fecha?: string): Promise<import('../types').RendicionCobradorResumenDTO> => {
  const params = fecha ? { fecha } : {};
  const response = await api.get<import('../types').RendicionCobradorResumenDTO>('/caja/rendicion-cobradores', { params });
  return response.data;
};

export const recibirRendicionBoveda = async (dto: import('../types').RecepcionBovedaRequestDTO): Promise<import('../types').EntregaBovedaDTO> => {
  const response = await api.post<import('../types').EntregaBovedaDTO>('/caja/boveda/recepcion', dto);
  return response.data;
};

export const getEntregasBoveda = async (desde?: string, hasta?: string): Promise<import('../types').EntregaBovedaDTO[]> => {
  const params: Record<string, string> = {};
  if (desde) params.desde = desde;
  if (hasta) params.hasta = hasta;
  const response = await api.get<import('../types').EntregaBovedaDTO[]>('/caja/boveda/entregas', { params });
  return response.data;
};


