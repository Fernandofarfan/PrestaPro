import axios from 'axios';

type ApiErrorBody = { message?: string; detail?: string; title?: string } | string | undefined;

export const getErrorMessage = (error: unknown, fallback = 'Ocurrió un error inesperado. Intente nuevamente.'): string => {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as ApiErrorBody;
    if (typeof data === 'string' && data.trim()) return data;
    if (data && typeof data === 'object') return data.message || data.detail || fallback;
  }
  return fallback;
};
