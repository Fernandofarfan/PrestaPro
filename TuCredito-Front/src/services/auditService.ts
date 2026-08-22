import api from '../lib/axios';
import type { AuditLogResponse } from '../types';

export const getAuditLogs = async (page = 1, pageSize = 50): Promise<AuditLogResponse> => {
  const response = await api.get<AuditLogResponse>('/audit', { params: { page, pageSize } });
  return response.data;
};
