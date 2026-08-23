import api from '../lib/axios';
import { 
  SuperAdminDashboardStatsDTO, 
  TenantSummaryDTO, 
  UpdateTenantPlanRequestDTO, 
  UpdateTenantBrandingDTO 
} from '../types';

export const getSuperAdminStats = async (): Promise<SuperAdminDashboardStatsDTO> => {
  const response = await api.get<SuperAdminDashboardStatsDTO>('/superadmin/stats');
  return response.data;
};

export const getAllTenants = async (): Promise<TenantSummaryDTO[]> => {
  const response = await api.get<TenantSummaryDTO[]>('/superadmin/tenants');
  return response.data;
};

export const updateTenantPlan = async (dto: UpdateTenantPlanRequestDTO): Promise<{ success: boolean; message: string }> => {
  const response = await api.put<{ success: boolean; message: string }>('/superadmin/tenants/plan', dto);
  return response.data;
};

export const toggleTenantStatus = async (idEmpresa: number): Promise<{ success: boolean; message: string }> => {
  const response = await api.put<{ success: boolean; message: string }>(`/superadmin/tenants/${idEmpresa}/toggle-status`);
  return response.data;
};

export const updateTenantBranding = async (idEmpresa: number, dto: UpdateTenantBrandingDTO): Promise<{ success: boolean; message: string }> => {
  const response = await api.put<{ success: boolean; message: string }>(`/superadmin/tenants/${idEmpresa}/branding`, dto);
  return response.data;
};
