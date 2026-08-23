import api from '../lib/axios';

export interface BackupSummaryDTO {
  empresaId: number;
  fechaGeneracion: string;
  totalRegistros: number;
  desglose: {
    prestamos: number;
    prestatarios: number;
    cuotas: number;
    pagos: number;
    movimientosCaja: number;
    cierresCaja: number;
  };
  estado: string;
  motorBd: string;
}

export async function getBackupSummary(): Promise<BackupSummaryDTO> {
  const response = await api.get<BackupSummaryDTO>('/backup/summary');
  return response.data;
}

export async function downloadBackupExport(): Promise<void> {
  const response = await api.get('/backup/export', {
    responseType: 'blob',
  });

  const url = window.URL.createObjectURL(new Blob([response.data]));
  const link = document.createElement('a');
  link.href = url;
  const dateStr = new Date().toISOString().replace(/[:.]/g, '-').slice(0, 19);
  link.setAttribute('download', `PrestaPro_Backup_${dateStr}.json`);
  document.body.appendChild(link);
  link.click();
  window.URL.revokeObjectURL(url);
}

export interface RestoreBackupResult {
  success: boolean;
  message: string;
  totalRestaurados: number;
  desglose: {
    prestatarios: number;
    prestamos: number;
    cuotas: number;
    pagos: number;
    movimientosCaja: number;
    cierresCaja: number;
    entregasBoveda?: number;
  };
  fechaRestauracionUtc: string;
}

export async function restoreBackup(file: File): Promise<RestoreBackupResult> {
  const formData = new FormData();
  formData.append('file', file);

  const response = await api.post<RestoreBackupResult>('/backup/restore', formData, {
    headers: {
      'Content-Type': 'multipart/form-data',
    },
  });

  return response.data;
}

