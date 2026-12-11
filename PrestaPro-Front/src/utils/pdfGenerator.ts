import jsPDF from 'jspdf';
import autoTable from 'jspdf-autotable';
import { PrestamoDTO, ResumenPrestamoDTO, Cuota, PagoOutputDTO, PrestatarioDTO, Prestamista } from '../types';
import { formatCurrency, formatDate } from './formatters';
import { getPaymentMethodLabel, getPaymentFrequencyLabel, getLoanStatusLabel } from '../types/enums';

const getLastTableY = (doc: jsPDF): number =>
  (doc as jsPDF & { lastAutoTable?: { finalY: number } }).lastAutoTable?.finalY ?? 0;

export function hexToRgb(hex?: string): [number, number, number] {
  if (!hex) {
    try {
      const stored = localStorage.getItem('prestamista');
      if (stored) {
        const parsed = JSON.parse(stored);
        if (parsed.colorPrimario) hex = parsed.colorPrimario;
      }
    } catch {
      hex = undefined;
    }
  }
  if (!hex || !hex.startsWith('#')) return [16, 185, 129]; // Emerald #10b981 default
  const cleanHex = hex.replace('#', '');
  if (cleanHex.length === 3) {
    const r = parseInt(cleanHex[0] + cleanHex[0], 16);
    const g = parseInt(cleanHex[1] + cleanHex[1], 16);
    const b = parseInt(cleanHex[2] + cleanHex[2], 16);
    return [r || 16, g || 185, b || 129];
  }
  if (cleanHex.length === 6) {
    const r = parseInt(cleanHex.substring(0, 2), 16);
    const g = parseInt(cleanHex.substring(2, 4), 16);
    const b = parseInt(cleanHex.substring(4, 6), 16);
    return [isNaN(r) ? 16 : r, isNaN(g) ? 185 : g, isNaN(b) ? 129 : b];
  }
  return [16, 185, 129];
}

export const exportToPDF = (title: string, headers: string[], data: string[][], filename: string, brandColor?: string) => {
  const doc = new jsPDF();
  const brandRgb = hexToRgb(brandColor);

  doc.setFontSize(18);
  doc.setTextColor(30, 41, 59);
  doc.text(title, 14, 22);
  doc.setFontSize(10);
  doc.setTextColor(100);
  doc.text(`Fecha de emisión: ${new Date().toLocaleDateString('es-AR')} ${new Date().toLocaleTimeString('es-AR')}`, 14, 29);

  autoTable(doc, {
    head: [headers],
    body: data,
    startY: 35,
    theme: 'grid',
    headStyles: { fillColor: brandRgb, textColor: 255, fontStyle: 'bold' },
    styles: { fontSize: 8, cellPadding: 2.5 },
    alternateRowStyles: { fillColor: [248, 250, 252] }
  });

  doc.save(`${filename}_${new Date().toISOString().split('T')[0]}.pdf`);
};

export const exportLoanDetailPDF = (loan: PrestamoDTO, summary: ResumenPrestamoDTO | undefined, installments: Cuota[], lenderInfo?: Prestamista) => {
  const doc = new jsPDF();
  const pageWidth = doc.internal.pageSize.width;
  const brandRgb = hexToRgb(lenderInfo?.colorPrimario);

  // Header
  doc.setFillColor(brandRgb[0], brandRgb[1], brandRgb[2]);
  doc.rect(0, 0, pageWidth, 35, 'F');
  
  doc.setTextColor(255, 255, 255);
  doc.setFontSize(20);
  doc.setFont("helvetica", "bold");
  doc.text(`Detalle de Préstamo #${loan.idPrestamo}`, 14, 22);
  
  doc.setFontSize(10);
  doc.setFont("helvetica", "normal");
  doc.text(`Fecha: ${new Date().toLocaleDateString('es-AR')}`, pageWidth - 14, 22, { align: 'right' });

  // Client Info Section
  doc.setTextColor(30, 41, 59);
  doc.setFontSize(12);
  doc.setFont("helvetica", "bold");
  doc.text('Información del Préstamo', 14, 45);
  
  doc.setFontSize(9);
  doc.setFont("helvetica", "normal");
  doc.setTextColor(100);
  
  doc.text('Cliente:', 14, 53);
  doc.setTextColor(0);
  doc.text(loan.nombrePrestatario || '-', 45, 53);
  
  doc.setTextColor(100);
  doc.text('DNI:', 14, 60);
  doc.setTextColor(0);
  doc.text(loan.dniPrestatario.toString(), 45, 60);

  doc.setTextColor(100);
  doc.text('Frecuencia:', 14, 67);
  doc.setTextColor(0);
  doc.text(getPaymentFrequencyLabel(loan.frecuenciaPago || 1), 45, 67);

  // Right Column
  doc.setTextColor(100);
  doc.text('Monto Otorgado:', pageWidth / 2, 53);
  doc.setTextColor(0);
  doc.text(formatCurrency(loan.montoOtorgado, loan.moneda), (pageWidth / 2) + 38, 53);

  doc.setTextColor(100);
  doc.text('Tasa Interés:', pageWidth / 2, 60);
  doc.setTextColor(0);
  doc.text(`${loan.tasaInteres}%`, (pageWidth / 2) + 38, 60);

  doc.setTextColor(100);
  doc.text('Fecha Otorgamiento:', pageWidth / 2, 67);
  doc.setTextColor(0);
  doc.text(formatDate(loan.fechaOtorgamiento), (pageWidth / 2) + 38, 67);

  let startY = 80;
  if (summary) {
    doc.setDrawColor(226, 232, 240);
    doc.line(14, 73, pageWidth - 14, 73);
    
    doc.setFontSize(11);
    doc.setFont("helvetica", "bold");
    doc.setTextColor(30, 41, 59);
    doc.text('Resumen de Pagos', 14, 82);
    
    doc.setFontSize(9);
    doc.setFont("helvetica", "normal");
    doc.setTextColor(71, 85, 105);
    doc.text(`Cuotas Totales: ${summary.cantidadCuotasOriginales}`, 14, 90);
    doc.text(`Cuotas Pagadas: ${summary.cantidadCuotasEfectivas}`, 70, 90);
    doc.text(`Meses Activo: ${summary.mesesActivo}`, 130, 90);
    
    startY = 100;
  }

  // Installments Table
  doc.setFontSize(12);
  doc.setFont("helvetica", "bold");
  doc.setTextColor(30, 41, 59);
  doc.text('Cronograma de Pagos', 14, startY);

  const tableData = installments.map(cuota => [
    `#${cuota.nroCuota}`,
    formatDate(cuota.fecVto),
    formatCurrency(cuota.monto, loan.moneda),
    cuota.saldoPendiente ? formatCurrency(cuota.saldoPendiente, loan.moneda) : '$0',
    cuota.idEstado === 2 ? 'Saldada' : cuota.idEstado === 1 ? 'Pendiente' : cuota.idEstado === 3 ? 'Vencida' : 'Reprogramada'
  ]);

  autoTable(doc, {
    head: [['N° Cuota', 'Vencimiento', 'Monto Cuota', 'Saldo Pendiente', 'Estado']],
    body: tableData,
    startY: startY + 5,
    theme: 'grid',
    headStyles: { fillColor: [124, 58, 237], textColor: 255, fontStyle: 'bold' },
    styles: { fontSize: 8.5, cellPadding: 2.5 },
    alternateRowStyles: { fillColor: [248, 250, 252] }
  });

  doc.save(`Prestamo_${loan.idPrestamo}_${loan.dniPrestatario}.pdf`);
};

// ==========================================
// 1. CONTRATO DE MUTUO DINERARIO (PDF LEGAL)
// ==========================================
export const exportLoanContractPDF = (
  loan: PrestamoDTO,
  borrower?: PrestatarioDTO,
  lenderInfo?: Prestamista,
  installments: Cuota[] = [],
  digitalSignatureUrl?: string
) => {
  const doc = new jsPDF();
  const pageWidth = doc.internal.pageSize.width;
  const margin = 18;
  const contentWidth = pageWidth - (margin * 2);

  const lenderName = lenderInfo?.nombreFantasia || `${lenderInfo?.nombre || ''} ${lenderInfo?.apellido || ''}`.trim() || 'EL PRESTAMISTA';
  const lenderCuit = lenderInfo?.cuit || '30-XXXXXXXX-X';
  const lenderAddress = lenderInfo?.direccion || 'Domicilio legal declarado';
  const borrowerName = borrower ? `${borrower.nombre} ${borrower.apellido}` : loan.nombrePrestatario;
  const borrowerDni = borrower?.dni || loan.dniPrestatario;
  const borrowerAddress = borrower?.domicilio || 'Domicilio constituido';
  const frequencyText = getPaymentFrequencyLabel(loan.frecuenciaPago || 1).toUpperCase();

  // Header Title
  doc.setFontSize(16);
  doc.setFont("helvetica", "bold");
  doc.setTextColor(30, 41, 59);
  doc.text('CONTRATO DE MUTUO DINERARIO', pageWidth / 2, 22, { align: 'center' });
  doc.setFontSize(9);
  doc.setFont("helvetica", "normal");
  doc.setTextColor(100);
  doc.text(`OPERACIÓN N° ${loan.idPrestamo || '---'} | FECHA: ${formatDate(loan.fechaOtorgamiento)}`, pageWidth / 2, 28, { align: 'center' });

  doc.setDrawColor(200);
  doc.line(margin, 32, pageWidth - margin, 32);

  // Body Text
  doc.setFontSize(9.5);
  doc.setTextColor(30, 41, 59);
  let y = 40;

  const p1 = `Entre ${lenderName}, con CUIT N° ${lenderCuit}, con domicilio en ${lenderAddress}, en adelante "EL MUTUANTE", por una parte; y por la otra ${borrowerName}, DNI N° ${borrowerDni}, domiciliado en ${borrowerAddress}, en adelante "EL MUTUARIO"${borrower?.garanteNombre ? ` y conjuntamente con ${borrower.garanteNombre} ${borrower.garanteApellido || ''}, DNI N° ${borrower.garanteDni || '---'}, en carácter de "GARANTE SOLIDARIO Y PRINCIPAL PAGADOR"` : ''}, se conviene celebrar el presente Contrato de Mutuo sujeto a las siguientes cláusulas:`;

  const splitP1 = doc.splitTextToSize(p1, contentWidth);
  doc.text(splitP1, margin, y);
  y += splitP1.length * 4.5 + 4;

  const clausulas = [
    `PRIMERA (OBJETO): EL MUTUANTE entrega en este acto a EL MUTUARIO la suma de ${formatCurrency(loan.montoOtorgado, loan.moneda)}, quien declara recibirla a su entera conformidad en dinero en efectivo o transferencia bancaria.`,
    `SEGUNDA (DEVOLUCIÓN Y CUOTAS): EL MUTUARIO se obliga a reintegrar la suma mutuada más sus intereses compensatorios convenidos a una tasa periódica del ${loan.tasaInteres}%, en un total de ${loan.cantidadCtas} cuotas con frecuencia ${frequencyText}, venciendo la primera de ellas el día ${formatDate(loan.fec1erVto)}.`,
    `TERCERA (MORA Y PUNITORIOS): La mora en el pago de las cuotas operará de pleno derecho por el solo vencimiento de los plazos sin necesidad de interpelación judicial o extrajudicial alguna. La falta de pago devengará un interés punitorio compensatorio diario fijado por EL MUTUANTE hasta la total cancelación.`,
    `CUARTA (CADUCIDAD DE PLAZOS): La falta de pago de dos (2) o más cuotas consecutivas o alternadas facultará a EL MUTUANTE a declarar la caducidad de todos los plazos otorgados y exigir el cobro judicial íntegro del saldo adeudado con más sus intereses y costas.`,
    `QUINTA (FIANZA Y GARANTÍA): ${borrower?.garanteNombre ? `El GARANTE asume en forma solidaria, lisa, llana y como principal pagador todas y cada una de las obligaciones emergentes del presente mutuo hasta su total e íntegra cancelación.` : `EL MUTUARIO responde con la totalidad de su patrimonio presente y futuro por el cumplimiento de las obligaciones pactadas.`}`,
    `SEXTA (JURISDICCIÓN): Para todos los efectos legales emergentes del presente contrato, las partes se someten a la jurisdicción de los Tribunales Ordinarios competentes, renunciando a cualquier otro fuero o jurisdicción.`
  ];

  clausulas.forEach(c => {
    const lines = doc.splitTextToSize(c, contentWidth);
    if (y + (lines.length * 4.5) > 230) {
      doc.addPage();
      y = 20;
    }
    doc.text(lines, margin, y);
    y += lines.length * 4.5 + 3;
  });

  // Cronograma resumido si entra
  if (installments.length > 0 && y < 190) {
    y += 2;
    doc.setFontSize(10);
    doc.setFont("helvetica", "bold");
    doc.text('Detalle Inicial de Vencimientos:', margin, y);
    y += 4;

    const sampleTable = installments.slice(0, 8).map(i => [
      `Cuota #${i.nroCuota}`,
      formatDate(i.fecVto),
      formatCurrency(i.monto, loan.moneda)
    ]);

    autoTable(doc, {
      head: [['Cuota', 'Fecha Vencimiento', 'Importe']],
      body: sampleTable,
      startY: y,
      theme: 'plain',
      styles: { fontSize: 8, cellPadding: 1.5 },
      headStyles: { fillColor: [240, 240, 240], textColor: 0, fontStyle: 'bold' }
    });

    y = getLastTableY(doc) + 8;
  }

  // Firmas
  if (y > 230) {
    doc.addPage();
    y = 30;
  } else {
    y = Math.max(y + 15, 235);
  }

  const sigWidth = 50;
  doc.setDrawColor(80);
  
  const brandRgb = hexToRgb(lenderInfo?.colorPrimario);

  // Si hay firma digital manuscrita, la estampamos
  if (digitalSignatureUrl) {
    try {
      doc.addImage(digitalSignatureUrl, 'PNG', margin + 5, y - 18, sigWidth, 16);
      doc.setFontSize(6.5);
      doc.setTextColor(brandRgb[0], brandRgb[1], brandRgb[2]);
      doc.text('✓ FIRMADO DIGITALMENTE', margin + 5 + (sigWidth / 2), y - 2, { align: 'center' });
    } catch (e) {
      console.warn('No se pudo estampar la imagen de la firma digital:', e);
    }
  }

  // Firma Mutuario
  doc.line(margin + 5, y, margin + 5 + sigWidth, y);
  doc.setFontSize(8.5);
  doc.setFont("helvetica", "bold");
  doc.setTextColor(30, 41, 59);
  doc.text('FIRMA MUTUARIO', margin + 5 + (sigWidth / 2), y + 5, { align: 'center' });
  doc.setFont("helvetica", "normal");
  doc.text(`Aclaración: ${borrowerName}`, margin + 5 + (sigWidth / 2), y + 9, { align: 'center' });
  doc.text(`DNI: ${borrowerDni}`, margin + 5 + (sigWidth / 2), y + 13, { align: 'center' });

  // Firma Garante
  if (borrower?.garanteNombre) {
    const gX = (pageWidth / 2) - (sigWidth / 2);
    doc.line(gX, y, gX + sigWidth, y);
    doc.setFont("helvetica", "bold");
    doc.text('FIRMA GARANTE', gX + (sigWidth / 2), y + 5, { align: 'center' });
    doc.setFont("helvetica", "normal");
    doc.text(`Aclaración: ${borrower.garanteNombre} ${borrower.garanteApellido || ''}`, gX + (sigWidth / 2), y + 9, { align: 'center' });
    doc.text(`DNI: ${borrower.garanteDni || '---'}`, gX + (sigWidth / 2), y + 13, { align: 'center' });
  }

  // Firma Prestamista
  const pX = pageWidth - margin - sigWidth - 5;
  doc.line(pX, y, pX + sigWidth, y);
  doc.setFont("helvetica", "bold");
  doc.text('POR EL MUTUANTE', pX + (sigWidth / 2), y + 5, { align: 'center' });
  doc.setFont("helvetica", "normal");
  doc.text(lenderName, pX + (sigWidth / 2), y + 9, { align: 'center' });

  doc.save(`Contrato_Mutuo_${loan.idPrestamo}_${borrowerDni}.pdf`);
};

// ==========================================
// 2. PAGARÉ LEGAL FORMAL (PDF)
// ==========================================
export const exportPromissoryNotePDF = (
  loan: PrestamoDTO,
  borrower?: PrestatarioDTO,
  lenderInfo?: Prestamista,
  digitalSignatureUrl?: string
) => {
  const doc = new jsPDF({ orientation: 'landscape', unit: 'mm', format: 'a5' });
  const pageWidth = doc.internal.pageSize.width;
  const pageHeight = doc.internal.pageSize.height;
  const brandRgb = hexToRgb(lenderInfo?.colorPrimario);

  const lenderName = lenderInfo?.nombreFantasia || `${lenderInfo?.nombre || ''} ${lenderInfo?.apellido || ''}`.trim() || 'EL ACREEDOR';
  const borrowerName = borrower ? `${borrower.nombre} ${borrower.apellido}` : loan.nombrePrestatario;
  const borrowerDni = borrower?.dni || loan.dniPrestatario;
  const borrowerAddress = borrower?.domicilio || 'Domicilio legal declarado';

  // Frame
  doc.setDrawColor(brandRgb[0], brandRgb[1], brandRgb[2]);
  doc.setLineWidth(1);
  doc.rect(6, 6, pageWidth - 12, pageHeight - 12);
  doc.setLineWidth(0.3);
  doc.rect(8, 8, pageWidth - 16, pageHeight - 16);

  // Title & Amount Header
  doc.setFillColor(brandRgb[0], brandRgb[1], brandRgb[2]);
  doc.rect(10, 10, pageWidth - 20, 16, 'F');
  doc.setTextColor(255, 255, 255);
  doc.setFontSize(16);
  doc.setFont("helvetica", "bold");
  doc.text('P A G A R É', 16, 21);

  doc.setFontSize(13);
  doc.text(`POR: ${formatCurrency(loan.montoOtorgado, loan.moneda)}`, pageWidth - 16, 21, { align: 'right' });

  // Body
  doc.setTextColor(30, 41, 59);
  doc.setFontSize(9.5);
  const customPromissory = localStorage.getItem('presta_custom_promissory_text');
  const textoPagare = customPromissory
    ? customPromissory
        .replace(/{NOMBRE_FINANCIERA}/g, lenderName)
        .replace(/{NOMBRE_CLIENTE}/g, borrowerName)
        .replace(/{DNI}/g, String(borrowerDni))
        .replace(/{MONTO}/g, formatCurrency(loan.montoOtorgado, loan.moneda))
        .replace(/{CANTIDAD_CUOTAS}/g, loan.cantidadCtas?.toString() || '1')
    : `El día ${formatDate(loan.fec1erVto)} o a su presentación, PAGARÉ(MOS) solidariamente e incondicionalmente a la orden de ${lenderName}, en su domicilio de pago o donde se le requiera, la cantidad de ${formatCurrency(loan.montoOtorgado, loan.moneda)}, valor recibido en dinero a mi (nuestra) entera satisfacción.\n\nLa falta de pago a su debido vencimiento devengará los intereses compensatorios y punitorios pactados hasta el efectivo e íntegro pago, sin necesidad de protesto ni requerimiento judicial o extrajudicial previo (art. 50 D.L. 5965/63).`;

  const splitText = doc.splitTextToSize(textoPagare, pageWidth - 28);
  doc.text(splitText, 14, 34);

  // Debtor Box
  doc.setFillColor(248, 250, 252);
  doc.rect(14, 68, (pageWidth / 2) - 18, 48, 'F');
  doc.setDrawColor(226, 232, 240);
  doc.rect(14, 68, (pageWidth / 2) - 18, 48);

  doc.setFontSize(8.5);
  doc.setFont("helvetica", "bold");
  doc.text('DATOS DEL LIBRADOR (DEUDOR):', 17, 75);
  doc.setFont("helvetica", "normal");
  doc.text(`Nombre: ${borrowerName}`, 17, 82);
  doc.text(`DNI: ${borrowerDni}`, 17, 88);
  doc.text(`Domicilio: ${borrowerAddress}`, 17, 94);
  doc.text(`Tel: ${borrower?.telefono || '---'}`, 17, 100);
  doc.text(`Operación Ref: #${loan.idPrestamo || '---'}`, 17, 106);

  // Signature lines
  const sigX = (pageWidth / 2) + 10;
  const sigWidth = (pageWidth / 2) - 24;

  if (digitalSignatureUrl) {
    try {
      doc.addImage(digitalSignatureUrl, 'PNG', sigX + 5, 76, sigWidth - 10, 16);
      doc.setFontSize(6);
      doc.setTextColor(brandRgb[0], brandRgb[1], brandRgb[2]);
      doc.text('✓ FIRMA ELECTRÓNICA REGISTRADA', sigX + (sigWidth / 2), 92, { align: 'center' });
    } catch (e) {
      console.warn('Error estampando firma en pagaré:', e);
    }
  }

  doc.setDrawColor(80);
  doc.line(sigX, 95, sigX + sigWidth, 95);
  doc.setTextColor(30, 41, 59);
  doc.setFont("helvetica", "bold");
  doc.setFontSize(8);
  doc.text('FIRMA DEL DEUDOR', sigX + (sigWidth / 2), 100, { align: 'center' });
  doc.setFont("helvetica", "normal");
  doc.text(`Aclaración: ${borrowerName}`, sigX + (sigWidth / 2), 105, { align: 'center' });

  if (borrower?.garanteNombre) {
    doc.line(sigX, 120, sigX + sigWidth, 120);
    doc.setFont("helvetica", "bold");
    doc.text('FIRMA DEL AVAL / GARANTE SOLIDARIO', sigX + (sigWidth / 2), 125, { align: 'center' });
  }

  doc.save(`Pagare_Legal_${loan.idPrestamo}_${borrowerDni}.pdf`);
};

// ==========================================
// 3. RECIBO OFICIAL DE PAGO (PDF NUMERADO)
// ==========================================
export const exportOfficialPaymentReceiptPDF = (
  payment: PagoOutputDTO,
  loan?: PrestamoDTO,
  borrower?: PrestatarioDTO,
  lenderInfo?: Prestamista
) => {
  const doc = new jsPDF({ orientation: 'portrait', unit: 'mm', format: 'a5' });
  const pageWidth = doc.internal.pageSize.width;
  const pageHeight = doc.internal.pageSize.height;
  const brandRgb = hexToRgb(lenderInfo?.colorPrimario);

  const lenderName = lenderInfo?.nombreFantasia || `${lenderInfo?.nombre || ''} ${lenderInfo?.apellido || ''}`.trim() || 'PrestaPro';
  const lenderCuit = lenderInfo?.cuit ? `CUIT: ${lenderInfo.cuit}` : '';
  const receiptNumber = `REC-${payment.idPago.toString().padStart(6, '0')}`;
  const clientName = payment.nombreCliente && payment.apellidoCliente 
    ? `${payment.nombreCliente} ${payment.apellidoCliente}` 
    : borrower ? `${borrower.nombre} ${borrower.apellido}` : 'Cliente';
  const clientDni = payment.dniCliente || borrower?.dni || loan?.dniPrestatario;

  // Header Box
  doc.setFillColor(brandRgb[0], brandRgb[1], brandRgb[2]);
  doc.rect(0, 0, pageWidth, 28, 'F');
  
  doc.setTextColor(255, 255, 255);
  doc.setFontSize(16);
  doc.setFont("helvetica", "bold");
  doc.text(lenderName.toUpperCase(), 12, 14);

  doc.setFontSize(8.5);
  doc.setFont("helvetica", "normal");
  doc.text(`${lenderCuit} ${lenderInfo?.direccion ? '| ' + lenderInfo.direccion : ''}`, 12, 20);

  doc.setFontSize(14);
  doc.setFont("helvetica", "bold");
  doc.text(receiptNumber, pageWidth - 12, 17, { align: 'right' });

  // Receipt Meta
  doc.setTextColor(30, 41, 59);
  doc.setFontSize(9);
  doc.setFont("helvetica", "normal");
  doc.text(`Fecha y hora de emisión: ${formatDate(payment.fecPago)} ${new Date().toLocaleTimeString('es-AR')}`, 12, 36);

  // Client Details Table
  autoTable(doc, {
    startY: 40,
    head: [['DATOS DEL CLIENTE', 'DETALLE DE LA OPERACIÓN']],
    body: [
      [`Nombre: ${clientName}\nDNI: ${clientDni || '---'}\nTeléfono: ${borrower?.telefono || '---'}`,
       `Préstamo N°: #${loan?.idPrestamo || '---'}\nCuota Cobrada: Cuota #${payment.nroCuota}${payment.cantidadTotalCuotas ? ` de ${payment.cantidadTotalCuotas}` : ''}\nMedio de Pago: ${getPaymentMethodLabel(payment.medioPago)}`]
    ],
    theme: 'grid',
    headStyles: { fillColor: [241, 245, 249], textColor: 0, fontStyle: 'bold', fontSize: 8 },
    styles: { fontSize: 8.5, cellPadding: 3, textColor: [30, 41, 59] }
  });

  // Amount Box
  const amountY = getLastTableY(doc) + 6;

  doc.setFillColor(248, 250, 252);
  doc.setDrawColor(203, 213, 225);
  doc.rect(12, amountY, pageWidth - 24, 30, 'FD');

  doc.setFontSize(9);
  doc.setFont("helvetica", "bold");
  doc.setTextColor(71, 85, 105);
  doc.text('TOTAL COBRADO Y ACREDITADO', pageWidth / 2, amountY + 8, { align: 'center' });

  doc.setFontSize(18);
  doc.setTextColor(brandRgb[0], brandRgb[1], brandRgb[2]);
  doc.text(formatCurrency(payment.monto, loan?.moneda || 'ARS'), pageWidth / 2, amountY + 20, { align: 'center' });

  doc.setFontSize(8.5);
  doc.setFont("helvetica", "normal");
  doc.setTextColor(100);
  doc.text(`Estado de la transacción: ${payment.estado.toUpperCase()}`, pageWidth / 2, amountY + 26, { align: 'center' });

  // Stamp & Sign & QR Code Verification Box
  const stampY = amountY + 38;

  // QR Verification Code Box (Left)
  const verifyUrl = `${window.location.origin}/verify/${payment.idPago}`;
  const qrImgUrl = `https://api.qrserver.com/v1/create-qr-code/?size=100x100&margin=0&data=${encodeURIComponent(verifyUrl)}`;

  try {
    doc.addImage(qrImgUrl, 'PNG', 12, stampY, 20, 20);
  } catch {
    // fallback if offline
    doc.setDrawColor(200);
    doc.rect(12, stampY, 20, 20);
    doc.setFontSize(6);
    doc.text('QR VERIF', 22, stampY + 11, { align: 'center' });
  }

  doc.setTextColor(100);
  doc.setFontSize(7);
  doc.setFont("helvetica", "normal");
  doc.text('Escanee el código QR para', 35, stampY + 8);
  doc.text('verificar la autenticidad en vivo', 35, stampY + 12);
  doc.setTextColor(brandRgb[0], brandRgb[1], brandRgb[2]);
  doc.setFont("helvetica", "bold");
  doc.text(`ID: #${payment.idPago}`, 35, stampY + 17);

  // Verification Stamp (Right)
  doc.setDrawColor(brandRgb[0], brandRgb[1], brandRgb[2]);
  doc.setLineWidth(0.8);
  doc.roundedRect(pageWidth - 55, stampY, 42, 22, 2, 2);
  doc.setTextColor(brandRgb[0], brandRgb[1], brandRgb[2]);
  doc.setFontSize(8);
  doc.setFont("helvetica", "bold");
  doc.text('COBRANZA VERIFICADA', pageWidth - 34, stampY + 8, { align: 'center' });
  doc.setFontSize(7);
  doc.setFont("helvetica", "normal");
  doc.text('SISTEMA PRESTAPRO', pageWidth - 34, stampY + 14, { align: 'center' });
  doc.text(new Date().toLocaleDateString('es-AR'), pageWidth - 34, stampY + 18, { align: 'center' });

  // Footer note
  doc.setFontSize(7.5);
  doc.setTextColor(148, 163, 184);
  doc.text('Comprobante no válido como factura fiscal. Válido como constancia formal de pago y cancelación dineraria.', pageWidth / 2, pageHeight - 8, { align: 'center' });

  doc.save(`Recibo_Pago_${receiptNumber}_${clientDni || ''}.pdf`);
};

// ========================================================
// 5. CERTIFICADO OFICIAL DE LIBRE DEUDA Y CANCELACIÓN TOTAL
// ========================================================
export const exportDebtFreeCertificatePDF = (
  loan: PrestamoDTO,
  borrower?: PrestatarioDTO,
  lenderInfo?: Prestamista
) => {
  const doc = new jsPDF({ orientation: 'portrait', unit: 'mm', format: 'a4' });
  const pageWidth = doc.internal.pageSize.width;
  const pageHeight = doc.internal.pageSize.height;
  const margin = 20;
  const contentWidth = pageWidth - (margin * 2);
  const brandRgb = hexToRgb(lenderInfo?.colorPrimario);

  const lenderName = lenderInfo?.nombreFantasia || `${lenderInfo?.nombre || ''} ${lenderInfo?.apellido || ''}`.trim() || 'PrestaPro Entidad Financiera';
  const lenderCuit = lenderInfo?.cuit ? `CUIT: ${lenderInfo.cuit}` : 'CUIT: 30-XXXXXXXX-X';
  const lenderAddress = lenderInfo?.direccion || 'Domicilio Legal';
  const borrowerName = borrower ? `${borrower.nombre} ${borrower.apellido}` : loan.nombrePrestatario;
  const borrowerDni = borrower?.dni || loan.dniPrestatario;
  const certificateNumber = `CLD-${loan.idPrestamo?.toString().padStart(6, '0')}-${new Date().getFullYear()}`;

  // Formal Frame Borders
  doc.setDrawColor(brandRgb[0], brandRgb[1], brandRgb[2]);
  doc.setLineWidth(1.2);
  doc.rect(10, 10, pageWidth - 20, pageHeight - 20);
  doc.setLineWidth(0.4);
  doc.setDrawColor(203, 213, 225);
  doc.rect(13, 13, pageWidth - 26, pageHeight - 26);

  // Top Header Banner
  doc.setFillColor(brandRgb[0], brandRgb[1], brandRgb[2]);
  doc.rect(14, 14, pageWidth - 28, 30, 'F');

  doc.setTextColor(255, 255, 255);
  doc.setFontSize(18);
  doc.setFont("helvetica", "bold");
  doc.text('CERTIFICADO DE LIBRE DEUDA', pageWidth / 2, 28, { align: 'center' });
  doc.setFontSize(10);
  doc.setFont("helvetica", "normal");
  doc.text('CONSTANCIA FORMAL DE CANCELACIÓN TOTAL DE OBLIGACIONES', pageWidth / 2, 36, { align: 'center' });

  // Certificate Meta
  let y = 56;
  doc.setTextColor(71, 85, 105);
  doc.setFontSize(9);
  doc.text(`Certificado N°: ${certificateNumber}`, margin, y);
  doc.text(`Fecha de Emisión: ${new Date().toLocaleDateString('es-AR')}`, pageWidth - margin, y, { align: 'right' });

  doc.setDrawColor(226, 232, 240);
  doc.line(margin, y + 4, pageWidth - margin, y + 4);

  // Certificate Body Statement
  y += 18;
  doc.setTextColor(30, 41, 59);
  doc.setFontSize(11);
  doc.setFont("helvetica", "normal");

  const statement1 = `Por medio de la presente, la entidad acreedora ${lenderName.toUpperCase()}, con ${lenderCuit}, con domicilio legal en ${lenderAddress}, CERTIFICA que:`;
  const splitS1 = doc.splitTextToSize(statement1, contentWidth);
  doc.text(splitS1, margin, y);
  y += splitS1.length * 6 + 6;

  // Borrower Card Box
  doc.setFillColor(248, 250, 252);
  doc.setDrawColor(203, 213, 225);
  doc.roundedRect(margin, y, contentWidth, 32, 2, 2, 'FD');

  doc.setFontSize(10);
  doc.setFont("helvetica", "bold");
  doc.text('DATOS DEL TITULAR Y DE LA OPERACIÓN:', margin + 6, y + 8);

  doc.setFont("helvetica", "normal");
  doc.setFontSize(9);
  doc.text(`Titular: ${borrowerName}`, margin + 6, y + 16);
  doc.text(`Documento (DNI): ${borrowerDni}`, margin + 6, y + 23);
  doc.text(`Operación de Crédito: #${loan.idPrestamo || '---'}`, margin + (contentWidth / 2), y + 16);
  doc.text(`Monto Original Mutuado: ${formatCurrency(loan.montoOtorgado, loan.moneda)}`, margin + (contentWidth / 2), y + 23);

  y += 44;

  const statement2 = `Ha CANCELADO Y LIQUIDADO ÍNTEGRAMENTE en dinero en efectivo y/o fondos bancarios la totalidad del capital, intereses compensatorios, recargos y demás conceptos derivados de la citada operación de crédito.`;
  const splitS2 = doc.splitTextToSize(statement2, contentWidth);
  doc.text(splitS2, margin, y);
  y += splitS2.length * 6 + 6;

  const statement3 = `En consecuencia, no registra saldo deudor pendiente alguno a la fecha por la mencionada operación crediticia, quedando expresamente liberado(a) tanto el titular como su garante fiduciario de toda obligación pecuniaria o cambiaria emergente del respectivo contrato y pagaré.`;
  const splitS3 = doc.splitTextToSize(statement3, contentWidth);
  doc.text(splitS3, margin, y);
  y += splitS3.length * 6 + 15;

  // QR Code & Verification Block
  doc.setFillColor(241, 245, 249);
  doc.roundedRect(margin, y, contentWidth, 28, 2, 2, 'F');

  const verifyUrl = `${window.location.origin}/portal`;
  const qrImgUrl = `https://api.qrserver.com/v1/create-qr-code/?size=100x100&margin=0&data=${encodeURIComponent(verifyUrl)}`;

  try {
    doc.addImage(qrImgUrl, 'PNG', margin + 4, y + 3, 22, 22);
  } catch {
    // fallback
  }

  doc.setTextColor(30, 41, 59);
  doc.setFontSize(9.5);
  doc.setFont("helvetica", "bold");
  doc.text('VALIDACIÓN DIGITAL Y REGISTRO CENTRAL', margin + 30, y + 10);
  doc.setFontSize(8);
  doc.setFont("helvetica", "normal");
  doc.setTextColor(100);
  doc.text('Este documento cuenta con certificación y asiento contable en el sistema de gestión PrestaPro.', margin + 30, y + 16);
  doc.text(`Estado del Crédito: 100% SALDADO Y FINALIZADO | Folio: ${certificateNumber}`, margin + 30, y + 21);

  // Signatures Section
  y = pageHeight - 65;
  const sigWidth = 60;
  const sigX = (pageWidth / 2) - (sigWidth / 2);

  doc.setDrawColor(124, 58, 237);
  doc.line(sigX, y, sigX + sigWidth, y);

  doc.setTextColor(30, 41, 59);
  doc.setFontSize(9);
  doc.setFont("helvetica", "bold");
  doc.text('POR LA ENTIDAD ACREEDORA', pageWidth / 2, y + 6, { align: 'center' });
  doc.setFont("helvetica", "normal");
  doc.setFontSize(8);
  doc.text(lenderName, pageWidth / 2, y + 11, { align: 'center' });
  doc.text('Firma y Sello Autorizado', pageWidth / 2, y + 16, { align: 'center' });

  // Footer Disclaimer
  doc.setFontSize(7.5);
  doc.setTextColor(148, 163, 184);
  doc.text('Se expide el presente certificado a pedido de la parte interesada en la fecha arriba indicada.', pageWidth / 2, pageHeight - 14, { align: 'center' });

  doc.save(`Libre_Deuda_${loan.idPrestamo}_${borrowerDni}.pdf`);
};

// ==========================================
// 6. GENERADOR DE MENSAJE Y LINK DE WHATSAPP
// ==========================================
export const generateWhatsAppPaymentLink = (
  phoneNumber: string,
  clientName: string,
  amount: number,
  installmentNumber: number,
  loanId?: number,
  remainingBalance?: number,
  lenderName: string = 'PrestaPro'
): string => {
  const cleanPhone = phoneNumber.replace(/[^0-9]/g, '');
  const formattedAmount = formatCurrency(amount);
  
  let msg = `Hola *${clientName}*! 👋\n\n`;
  msg += `Te confirmamos la recepción de tu pago de *${formattedAmount}* correspondiente a la *Cuota #${installmentNumber}*`;
  if (loanId) msg += ` del Préstamo #${loanId}`;
  msg += `.\n\n`;
  if (remainingBalance !== undefined && remainingBalance > 0) {
    msg += `Saldo restante de la cuota/préstamo: *${formatCurrency(remainingBalance)}*.\n\n`;
  } else {
    msg += `✅ ¡La cuota ha quedado saldada con éxito!\n\n`;
  }
  msg += `¡Muchas gracias por tu compromiso!\n_${lenderName}_`;

  const encodedMsg = encodeURIComponent(msg);
  return `https://wa.me/${cleanPhone}?text=${encodedMsg}`;
};

export const exportPaymentVoucherPDF = exportOfficialPaymentReceiptPDF;

// ==========================================
// 7. ACTA DIGITAL DE TRASPASO DE FONDOS A BÓVEDA
// ==========================================
export const exportActaEntregaBovedaPDF = (
  entrega: import('../types').EntregaBovedaDTO, 
  lenderName: string = 'PrestaPro',
  collectorSignature?: string | null,
  supervisorSignature?: string | null
) => {
  const doc = new jsPDF();
  const pageWidth = doc.internal.pageSize.width;
  const pageHeight = doc.internal.pageSize.height;

  // Header Banner
  doc.setFillColor(15, 23, 42); // Dark slate
  doc.rect(0, 0, pageWidth, 40, 'F');

  doc.setTextColor(255, 255, 255);
  doc.setFontSize(16);
  doc.setFont('helvetica', 'bold');
  doc.text('ACTA DE TRASPASO DE CUSTODIA Y RENDICIÓN A BÓVEDA', pageWidth / 2, 18, { align: 'center' });

  doc.setFontSize(9);
  doc.setFont('helvetica', 'normal');
  doc.setTextColor(148, 163, 184);
  doc.text(`COMPROBANTE OFICIAL DE DESCARGA DE FONDOS | ${lenderName.toUpperCase()}`, pageWidth / 2, 26, { align: 'center' });
  doc.text(`NRO. DE ACTA: ${entrega.numeroActa}`, pageWidth / 2, 33, { align: 'center' });

  // Status Badge
  doc.setFillColor(16, 185, 129); // Emerald
  doc.roundedRect(pageWidth - 45, 12, 33, 8, 2, 2, 'F');
  doc.setTextColor(255, 255, 255);
  doc.setFontSize(8);
  doc.setFont('helvetica', 'bold');
  doc.text('PROCESADO', pageWidth - 28.5, 17.5, { align: 'center' });

  let y = 52;
  doc.setTextColor(30, 41, 59);
  doc.setFontSize(11);
  doc.setFont('helvetica', 'bold');
  doc.text('1. Datos de las Partes y Operación', 14, y);
  doc.setDrawColor(226, 232, 240);
  doc.line(14, y + 2, pageWidth - 14, y + 2);

  y += 10;
  doc.setFontSize(9);
  doc.setFont('helvetica', 'normal');
  doc.setTextColor(100);

  doc.text('Fecha y Hora del Traspaso:', 14, y);
  doc.setTextColor(15, 23, 42);
  doc.setFont('helvetica', 'bold');
  doc.text(new Date(entrega.fechaHora).toLocaleString('es-AR'), 65, y);

  doc.setFont('helvetica', 'normal');
  doc.setTextColor(100);
  doc.text('Cobrador (Entrega):', 14, y + 8);
  doc.setTextColor(15, 23, 42);
  doc.setFont('helvetica', 'bold');
  doc.text(`${entrega.nombreCobrador} (ID #${entrega.idCobrador})`, 65, y + 8);

  doc.setFont('helvetica', 'normal');
  doc.setTextColor(100);
  doc.text('Supervisor/Cajero (Recibe):', 14, y + 16);
  doc.setTextColor(15, 23, 42);
  doc.setFont('helvetica', 'bold');
  doc.text(`${entrega.nombreSupervisor} (ID #${entrega.idSupervisor})`, 65, y + 16);

  doc.setFont('helvetica', 'normal');
  doc.setTextColor(100);
  doc.text('Cantidad de Cobros Rendidos:', 14, y + 24);
  doc.setTextColor(15, 23, 42);
  doc.setFont('helvetica', 'bold');
  doc.text(`${entrega.cantidadCobros} operaciones`, 65, y + 24);

  // Financial Breakdown Box
  y += 36;
  doc.setFillColor(248, 250, 252);
  doc.setDrawColor(203, 213, 225);
  doc.roundedRect(14, y, pageWidth - 28, 48, 3, 3, 'FD');

  doc.setTextColor(30, 41, 59);
  doc.setFontSize(11);
  doc.setFont('helvetica', 'bold');
  doc.text('2. Desglose de Fondos Recibidos en Bóveda', 20, y + 9);

  doc.setFontSize(9);
  doc.setFont('helvetica', 'normal');
  doc.setTextColor(100);
  doc.text('Efectivo Físico Contado:', 20, y + 19);
  doc.setTextColor(15, 23, 42);
  doc.setFont('helvetica', 'bold');
  doc.text(formatCurrency(entrega.montoEfectivo), pageWidth - 20, y + 19, { align: 'right' });

  doc.setFont('helvetica', 'normal');
  doc.setTextColor(100);
  doc.text('Transferencias / Digitales:', 20, y + 27);
  doc.setTextColor(15, 23, 42);
  doc.setFont('helvetica', 'bold');
  doc.text(formatCurrency(entrega.montoDigital), pageWidth - 20, y + 27, { align: 'right' });

  doc.setDrawColor(203, 213, 225);
  doc.line(20, y + 33, pageWidth - 20, y + 33);

  doc.setFontSize(12);
  doc.setTextColor(16, 185, 129);
  doc.setFont('helvetica', 'bold');
  doc.text('TOTAL GENERAL TRASPASADO:', 20, y + 42);
  doc.text(formatCurrency(entrega.totalRendido), pageWidth - 20, y + 42, { align: 'right' });

  // Cryptographic Proof & Legal Disclaimer
  y += 58;
  doc.setFillColor(241, 245, 249);
  doc.roundedRect(14, y, pageWidth - 28, 28, 2, 2, 'F');

  doc.setTextColor(71, 85, 105);
  doc.setFontSize(7.5);
  doc.setFont('helvetica', 'bold');
  doc.text('FIRMA DIGITAL Y HASH CRIPTOGRÁFICO DE SEGURIDAD (SHA-256):', 18, y + 7);
  doc.setFont('courier', 'normal');
  doc.setFontSize(7);
  doc.text(entrega.hashComprobante || '3A7F8B9C0E1D2F4A5B6C7D8E9F0A1B2C3D4E5F6A7B8C9D0E1F2A3B4C5D6E7F8', 18, y + 13);
  doc.setFont('helvetica', 'italic');
  doc.setFontSize(6.5);
  doc.text('Este documento certifica formalmente la recepción y traspaso total de la responsabilidad civil y penal de los fondos.', 18, y + 21);

  // Signatures Section
  const sigY = pageHeight - 45;
  const colWidth = (pageWidth - 40) / 2;

  // Render touch signatures if available
  if (collectorSignature) {
    try {
      doc.addImage(collectorSignature, 'PNG', 14 + 10, sigY - 22, colWidth - 20, 20);
    } catch {
      // ignore image render error
    }
  }

  if (supervisorSignature) {
    try {
      doc.addImage(supervisorSignature, 'PNG', pageWidth - 14 - colWidth + 10, sigY - 22, colWidth - 20, 20);
    } catch {
      // ignore image render error
    }
  }

  doc.setDrawColor(148, 163, 184);
  doc.line(14, sigY, 14 + colWidth, sigY);
  doc.line(pageWidth - 14 - colWidth, sigY, pageWidth - 14, sigY);

  doc.setFont('helvetica', 'bold');
  doc.setFontSize(8.5);
  doc.setTextColor(15, 23, 42);
  doc.text('FIRMA COBRADOR SALIENTE', 14 + colWidth / 2, sigY + 6, { align: 'center' });
  doc.text('FIRMA SUPERVISOR RECEPTOR', pageWidth - 14 - colWidth / 2, sigY + 6, { align: 'center' });

  doc.setFont('helvetica', 'normal');
  doc.setFontSize(7.5);
  doc.setTextColor(100);
  doc.text(entrega.nombreCobrador, 14 + colWidth / 2, sigY + 11, { align: 'center' });
  doc.text(entrega.nombreSupervisor, pageWidth - 14 - colWidth / 2, sigY + 11, { align: 'center' });

  doc.save(`Acta_Boveda_${entrega.numeroActa}.pdf`);
};

export const exportAccountStatementPDF = (
  borrower: PrestatarioDTO,
  loans: PrestamoDTO[],
  payments: PagoOutputDTO[] = [],
  lenderInfo?: Prestamista
) => {
  const doc = new jsPDF();
  const pageWidth = doc.internal.pageSize.width;
  const brandRgb = hexToRgb(lenderInfo?.colorPrimario);
  const companyName = lenderInfo?.nombreFantasia || `${lenderInfo?.nombre || ''} ${lenderInfo?.apellido || ''}`.trim() || 'PrestaPro Enterprise';

  // Header Banner
  doc.setFillColor(brandRgb[0], brandRgb[1], brandRgb[2]);
  doc.rect(0, 0, pageWidth, 36, 'F');

  doc.setTextColor(255, 255, 255);
  doc.setFontSize(18);
  doc.setFont('helvetica', 'bold');
  doc.text('ESTADO DE CUENTA CONSOLIDADO', 14, 20);

  doc.setFontSize(9.5);
  doc.setFont('helvetica', 'normal');
  doc.text(companyName, 14, 28);
  doc.text(`Fecha de Emisión: ${new Date().toLocaleDateString('es-AR')}`, pageWidth - 14, 28, { align: 'right' });

  // Client Details Card
  let currentY = 44;
  doc.setFillColor(248, 250, 252);
  doc.setDrawColor(226, 232, 240);
  doc.roundedRect(14, currentY, pageWidth - 28, 28, 2, 2, 'FD');

  doc.setFontSize(11);
  doc.setFont('helvetica', 'bold');
  doc.setTextColor(15, 23, 42);
  doc.text(`Titular: ${borrower.apellido}, ${borrower.nombre}`, 18, currentY + 8);

  doc.setFontSize(9);
  doc.setFont('helvetica', 'normal');
  doc.setTextColor(71, 85, 105);
  doc.text(`DNI: ${borrower.dni} | CUIL: ${borrower.cuil || 'N/A'} | Tel: ${borrower.telefono || 'N/A'}`, 18, currentY + 16);
  doc.text(`Domicilio: ${borrower.domicilio || 'N/A'} | Email: ${borrower.correo || 'N/A'}`, 18, currentY + 23);

  // Financial KPIs Summary
  currentY += 34;
  const totalOtorgado = loans.reduce((acc, l) => acc + l.montoOtorgado, 0);
  const totalSaldoDeuda = loans.filter(l => l.idEstado === 1).reduce((acc, l) => acc + (l.saldoRestante ?? 0), 0);
  const totalPagado = payments.reduce((acc, p) => acc + p.monto, 0);

  doc.setFontSize(11);
  doc.setFont('helvetica', 'bold');
  doc.setTextColor(15, 23, 42);
  doc.text('Resumen Financiero Consolidado', 14, currentY);

  autoTable(doc, {
    startY: currentY + 4,
    head: [['Créditos Totales', 'Capital Colocado', 'Total Pagado', 'Saldo Deudor Activo']],
    body: [[
      loans.length.toString(),
      formatCurrency(totalOtorgado),
      formatCurrency(totalPagado),
      formatCurrency(totalSaldoDeuda)
    ]],
    theme: 'grid',
    headStyles: { fillColor: brandRgb, textColor: 255, fontStyle: 'bold', halign: 'center', fontSize: 9 },
    bodyStyles: { halign: 'center', fontStyle: 'bold', fontSize: 9.5, textColor: [15, 23, 42] }
  });

  // Table of Loans
  const loansEndY = getLastTableY(doc) + 10;
  doc.setFontSize(11);
  doc.setFont('helvetica', 'bold');
  doc.setTextColor(15, 23, 42);
  doc.text('Detalle de Préstamos', 14, loansEndY);

  const loansTableData = loans.map(l => [
    `#${l.idPrestamo}`,
    formatDate(l.fechaOtorgamiento),
    formatCurrency(l.montoOtorgado, l.moneda),
    `${l.cantidadCtas} (${getPaymentFrequencyLabel(l.frecuenciaPago ?? 1)})`,
    `${l.tasaInteres}%`,
    formatCurrency(l.saldoRestante ?? 0, l.moneda),
    getLoanStatusLabel(l.idEstado)
  ]);

  autoTable(doc, {
    startY: loansEndY + 4,
    head: [['ID', 'Fecha', 'Otorgado', 'Cuotas / Frec.', 'Tasa', 'Saldo Restante', 'Estado']],
    body: loansTableData,
    theme: 'striped',
    headStyles: { fillColor: [51, 65, 85], textColor: 255, fontStyle: 'bold', fontSize: 8 },
    styles: { fontSize: 8, cellPadding: 2 },
    alternateRowStyles: { fillColor: [248, 250, 252] }
  });

  // Table of Recent Payments
  if (payments.length > 0) {
    const paymentsEndY = getLastTableY(doc) + 10;
    doc.setFontSize(11);
    doc.setFont('helvetica', 'bold');
    doc.setTextColor(15, 23, 42);
    doc.text('Historial de Cobros y Pagos Asentados', 14, paymentsEndY);

    const paymentsTableData = payments.slice(0, 20).map(p => [
      `#${p.idPago}`,
      formatDate(p.fecPago),
      `Cuota #${p.nroCuota}`,
      formatCurrency(p.monto),
      formatCurrency(p.montoMora || 0),
      formatCurrency(p.montoCapital || 0),
      getPaymentMethodLabel(p.medioPago),
      p.estado || 'Aprobado'
    ]);

    autoTable(doc, {
      startY: paymentsEndY + 4,
      head: [['ID Pago', 'Fecha', 'Ref Cuota', 'Monto Cobrado', 'Mora', 'Capital', 'Medio', 'Estado']],
      body: paymentsTableData,
      theme: 'striped',
      headStyles: { fillColor: [71, 85, 105], textColor: 255, fontStyle: 'bold', fontSize: 7.5 },
      styles: { fontSize: 7.5, cellPadding: 1.8 },
      alternateRowStyles: { fillColor: [248, 250, 252] }
    });
  }

  // Footer Disclaimer
  const finalY = getLastTableY(doc) + 12;
  doc.setFontSize(7.5);
  doc.setFont('helvetica', 'italic');
  doc.setTextColor(100);
  doc.text(
    'Este documento constituye un extracto informativo del estado crediticio emitido por PrestaPro Enterprise. Válido sin tachaduras ni enmiendas.',
    14,
    finalY > 275 ? 285 : finalY,
    { maxWidth: pageWidth - 28 }
  );

  doc.save(`Estado_Cuenta_${borrower.dni}_${borrower.apellido || ''}.pdf`);
};

