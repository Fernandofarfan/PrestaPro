import api from '../lib/axios';
import { downloadBlob } from '../utils/exportUtils';

export const downloadLoansReport = async () => {
  const response = await api.get('/export/loans', { responseType: 'blob' });
  const filename = `Cartera_Prestamos_${new Date().toISOString().slice(0, 10)}.csv`;
  downloadBlob(new Blob([response.data], { type: 'text/csv;charset=utf-8;' }), filename);
};

export const downloadCashReport = async (desde?: string, hasta?: string) => {
  const params: Record<string, string> = {};
  if (desde) params.desde = desde;
  if (hasta) params.hasta = hasta;

  const response = await api.get('/export/cash', { params, responseType: 'blob' });
  const filename = `Libro_Caja_${new Date().toISOString().slice(0, 10)}.csv`;
  downloadBlob(new Blob([response.data], { type: 'text/csv;charset=utf-8;' }), filename);
};

export const downloadBorrowersReport = async () => {
  const response = await api.get('/export/borrowers', { responseType: 'blob' });
  const filename = `Padron_Clientes_${new Date().toISOString().slice(0, 10)}.csv`;
  downloadBlob(new Blob([response.data], { type: 'text/csv;charset=utf-8;' }), filename);
};

export const downloadCollectionsReport = async (fecha?: string) => {
  const params = fecha ? { fecha } : {};
  const response = await api.get('/export/collections', { params, responseType: 'blob' });
  const filename = `Rendicion_Cobranzas_${fecha || new Date().toISOString().slice(0, 10)}.csv`;
  downloadBlob(new Blob([response.data], { type: 'text/csv;charset=utf-8;' }), filename);
};

export const downloadAgingReport = async () => {
  const response = await api.get('/export/aging', { responseType: 'blob' });
  const filename = `Aging_Morosidad_${new Date().toISOString().slice(0, 10)}.csv`;
  downloadBlob(new Blob([response.data], { type: 'text/csv;charset=utf-8;' }), filename);
};

export const downloadAccountStatementCsv = async (dni: number, nombre?: string) => {
  const response = await api.get(`/export/account-statement/${dni}`, { responseType: 'blob' });
  const sanitizedName = nombre ? `_${nombre.replace(/[^a-zA-Z0-9]/g, '_')}` : '';
  const filename = `Estado_Cuenta_DNI_${dni}${sanitizedName}_${new Date().toISOString().slice(0, 10)}.csv`;
  downloadBlob(new Blob([response.data], { type: 'text/csv;charset=utf-8;' }), filename);
};

