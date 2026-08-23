import api from '../lib/axios';
import { PagoInputDTO, PagoOutputDTO } from '../types';

export const getPayments = async (): Promise<PagoOutputDTO[]> => {
  const response = await api.get('/payments'); // Ajustar endpoint si es necesario (el controller se llama PagoController)
  return response.data;
};

export const createPayment = async (data: PagoInputDTO): Promise<{ message: string }> => {
  const response = await api.post<{ message: string }>('/payments', data);
  return response.data;
};

export const registerAdvancePayment = async (data: PagoInputDTO): Promise<{ message: string }> => {
  const response = await api.post<{ message: string }>('/payments/advance', data);
  return response.data;
};

export const getPaymentById = async (id: number): Promise<PagoOutputDTO> => {
  const response = await api.get(`/payments/${id}`);
  return response.data;
};

export const getPaymentsByFilter = async (filters: { nombre?: string; mes?: number }): Promise<PagoOutputDTO[]> => {
  const params = new URLSearchParams();
  if (filters.nombre) params.append('nombre', filters.nombre);
  if (filters.mes) params.append('mes', filters.mes.toString());
  const response = await api.get(`/payments/filter?${params.toString()}`);
  return response.data;
};

export const getPaymentsPaged = async (filters: { nombre?: string; mes?: number; pageNumber?: number; pageSize?: number }): Promise<{ items: PagoOutputDTO[]; totalCount: number; totalPages: number; pageNumber: number; pageSize: number }> => {
  const params = new URLSearchParams();
  if (filters.nombre) params.append('nombre', filters.nombre);
  if (filters.mes) params.append('mes', filters.mes.toString());
  params.append('pageNumber', (filters.pageNumber || 1).toString());
  params.append('pageSize', (filters.pageSize || 20).toString());
  const response = await api.get(`/payments/paged?${params.toString()}`);
  return response.data;
};

export const updatePaymentStatus = async (id: number, estado: string): Promise<void> => {
  await api.put(`/payments/${id}/status`, JSON.stringify(estado), {
    headers: { 'Content-Type': 'application/json' }
  });
};

export const anularPago = async (id: number, motivo?: string): Promise<{ message: string }> => {
  const response = await api.post<{ message: string }>(`/payments/${id}/anular`, JSON.stringify(motivo || 'Anulación solicitada'), {
    headers: { 'Content-Type': 'application/json' }
  });
  return response.data;
};

export const registrarPagoCascada = async (data: import('../types').PagoCascadaRequestDTO): Promise<import('../types').PagoCascadaResponseDTO> => {
  const response = await api.post<import('../types').PagoCascadaResponseDTO>('/payments/cascada', data);
  return response.data;
};

