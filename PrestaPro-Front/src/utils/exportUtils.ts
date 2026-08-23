/**
 * Descarga un Blob directamente en el navegador del cliente con el nombre de archivo especificado.
 */
export const downloadBlob = (blob: Blob, filename: string) => {
  const url = window.URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.setAttribute('download', filename);
  document.body.appendChild(link);
  link.click();
  link.parentNode?.removeChild(link);
  window.URL.revokeObjectURL(url);
};

/**
 * Convierte un arreglo de objetos en un archivo CSV formateado con UTF-8 BOM para soporte total en Microsoft Excel.
 */
export const exportToCsv = <T extends Record<string, unknown>>(
  data: T[],
  filename: string,
  headersMap?: Record<keyof T, string>
) => {
  if (!data || !data.length) return;

  const keys = headersMap ? (Object.keys(headersMap) as (keyof T)[]) : (Object.keys(data[0]) as (keyof T)[]);
  const headers = headersMap ? Object.values(headersMap) : keys.map(String);

  const csvRows: string[] = [];
  csvRows.push(headers.join(';'));

  for (const row of data) {
    const values = keys.map((key) => {
      const val = row[key];
      if (val === null || val === undefined) return '';
      const str = String(val).replace(/;/g, ',').replace(/\n/g, ' ');
      return str;
    });
    csvRows.push(values.join(';'));
  }

  const csvContent = '\uFEFF' + csvRows.join('\r\n');
  const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' });
  downloadBlob(blob, filename.endsWith('.csv') ? filename : `${filename}.csv`);
};
