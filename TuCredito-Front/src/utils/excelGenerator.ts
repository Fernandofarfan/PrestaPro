import * as XLSX from 'xlsx';

export const exportToExcel = (data: Record<string, unknown>[], fileName: string, sheetName: string = 'Sheet1') => {
  if (!data || data.length === 0) {
    console.warn('No data to export');
    return;
  }

  const workbook = XLSX.utils.book_new();

  const worksheet = XLSX.utils.json_to_sheet(data);

  const columnWidths = data.reduce((acc: Record<number, number>, row: Record<string, unknown>) => {
    Object.keys(row).forEach((key, index) => {
      const cellValue = row[key] ? String(row[key]) : '';
      const currentWidth = acc[index] || 10;
      acc[index] = Math.max(currentWidth, cellValue.length + 2);
    });
    return acc;
  }, {});

  worksheet['!cols'] = Object.values(columnWidths).map((width) => ({ wch: width }));

  XLSX.utils.book_append_sheet(workbook, worksheet, sheetName);

  XLSX.writeFile(workbook, `${fileName}.xlsx`);
};
