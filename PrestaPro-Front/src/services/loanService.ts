import api from '../lib/axios';
import { 
  SimulacionPrestamoEntryDTO, 
  SimulacionPrestamoOutputDTO, 
  PrestamoDTO, 
  ResumenPrestamoDTO,
  RefinanciacionPreviewDTO,
  RefinanciarPrestamoRequestDTO,
  PayoffPreviewDTO,
  PayoffRequestDTO
} from '../types';

export interface CreateLoanResponse {
  message: string;
  idPrestamo?: number;
}

export const simulateLoan = async (data: SimulacionPrestamoEntryDTO): Promise<SimulacionPrestamoOutputDTO> => {
  const response = await api.post<SimulacionPrestamoOutputDTO>('/calculator/simulate', data);
  return response.data;
};

export const createLoan = async (data: PrestamoDTO): Promise<CreateLoanResponse> => {
  const response = await api.post<CreateLoanResponse>('/loans', data);
  return response.data;
};

export const getLoans = async (): Promise<PrestamoDTO[]> => {
  const response = await api.get('/loans');
  return response.data;
};

export const getLoansByBorrowerDni = async (dni: number): Promise<PrestamoDTO[]> => {
  const response = await api.get<PrestamoDTO[]>(`/loans/borrower/${dni}`);
  return response.data;
};

export const getLoanById = async (id: number): Promise<PrestamoDTO> => {
  const response = await api.get(`/loans/${id}`);
  return response.data;
};

export const getLoansByFilter = async (filters: { 
  nombre?: string; 
  estado?: number; 
  mesVto?: number; 
  anio?: number 
}): Promise<PrestamoDTO[]> => {
  const params = new URLSearchParams();
  if (filters.nombre) params.append('nombre', filters.nombre);
  if (filters.estado) params.append('estado', filters.estado.toString());
  if (filters.mesVto) params.append('mesVto', filters.mesVto.toString());
  if (filters.anio) params.append('anio', filters.anio.toString());

  const response = await api.get(`/loans/filter?${params.toString()}`);
  return response.data;
};

export const getLoansPaged = async (filters: { 
  nombre?: string; 
  estado?: number; 
  mesVto?: number; 
  anio?: number;
  pageNumber?: number;
  pageSize?: number;
}): Promise<{ items: PrestamoDTO[]; totalCount: number; totalPages: number; pageNumber: number; pageSize: number }> => {
  const params = new URLSearchParams();
  if (filters.nombre) params.append('nombre', filters.nombre);
  if (filters.estado) params.append('estado', filters.estado.toString());
  if (filters.mesVto) params.append('mesVto', filters.mesVto.toString());
  if (filters.anio) params.append('anio', filters.anio.toString());
  params.append('pageNumber', (filters.pageNumber || 1).toString());
  params.append('pageSize', (filters.pageSize || 20).toString());

  const response = await api.get(`/loans/paged?${params.toString()}`);
  return response.data;
};

export const getLoanSummary = async (id: number): Promise<ResumenPrestamoDTO> => {
  const response = await api.get(`/loans/${id}/summary`);
  return response.data;
};

export const archiveLoan = async (id: number): Promise<void> => {
  await api.put(`/loans/${id}/archive`);
};

export const deleteLoan = async (id: number): Promise<void> => {
  await api.delete(`/loans/${id}`);
};

export const getRefinanciacionPreview = async (id: number): Promise<RefinanciacionPreviewDTO> => {
  const response = await api.get<RefinanciacionPreviewDTO>(`/loans/${id}/refinanciar-preview`);
  return response.data;
};

export const refinanciarLoan = async (dto: RefinanciarPrestamoRequestDTO): Promise<PrestamoDTO> => {
  const response = await api.post<PrestamoDTO>('/loans/refinanciar', dto);
  return response.data;
};

export const getPayoffPreview = async (id: number): Promise<PayoffPreviewDTO> => {
  const response = await api.get<PayoffPreviewDTO>(`/loans/${id}/payoff-preview`);
  return response.data;
};

export const executePayoff = async (id: number, data: PayoffRequestDTO): Promise<{ message: string }> => {
  const response = await api.post<{ message: string }>(`/loans/${id}/payoff`, data);
  return response.data;
};


