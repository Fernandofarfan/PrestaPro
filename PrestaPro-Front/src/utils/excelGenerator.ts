import * as XLSX from 'xlsx';

export const exportToExcel = (data: Record<string, unknown>[], fileName: string, sheetName: string = 'Datos') => {
  if (!data || data.length === 0) {
    console.warn('No data to export');
    return;
  }

  const workbook = XLSX.utils.book_new();
  const worksheet = XLSX.utils.json_to_sheet(data);

  const columnWidths = data.reduce((acc: Record<number, number>, row: Record<string, unknown>) => {
    Object.keys(row).forEach((key, index) => {
      const cellValue = row[key] ? String(row[key]) : '';
      const currentWidth = acc[index] || 12;
      acc[index] = Math.max(currentWidth, cellValue.length + 3);
    });
    return acc;
  }, {});

  worksheet['!cols'] = Object.values(columnWidths).map((width) => ({ wch: width }));
  XLSX.utils.book_append_sheet(workbook, worksheet, sheetName);

  const timestamp = new Date().toISOString().split('T')[0];
  XLSX.writeFile(workbook, `${fileName}_${timestamp}.xlsx`);
};

export interface MultiSheetExcelConfig {
  sheetName: string;
  data: Record<string, unknown>[];
}

export const exportMultiSheetExcel = (sheets: MultiSheetExcelConfig[], fileName: string) => {
  if (!sheets || sheets.length === 0) return;

  const workbook = XLSX.utils.book_new();

  sheets.forEach((sheet) => {
    if (!sheet.data || sheet.data.length === 0) return;

    const worksheet = XLSX.utils.json_to_sheet(sheet.data);

    const columnWidths = sheet.data.reduce((acc: Record<number, number>, row: Record<string, unknown>) => {
      Object.keys(row).forEach((key, index) => {
        const cellValue = row[key] ? String(row[key]) : '';
        const currentWidth = acc[index] || 12;
        acc[index] = Math.max(currentWidth, cellValue.length + 3);
      });
      return acc;
    }, {});

    worksheet['!cols'] = Object.values(columnWidths).map((width) => ({ wch: width }));
    XLSX.utils.book_append_sheet(workbook, worksheet, sheet.sheetName.substring(0, 31));
  });

  const timestamp = new Date().toISOString().split('T')[0];
  XLSX.writeFile(workbook, `${fileName}_${timestamp}.xlsx`);
};
