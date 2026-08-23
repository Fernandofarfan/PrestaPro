import { Prestamista } from '../types';
import { formatCurrency, formatDate } from './formatters';
import { getPaymentMethodLabel } from '../types/enums';

export interface ThermalReceiptOptions {
  paperWidth?: '58mm' | '80mm';
  companyName?: string;
  companyCuit?: string;
  companyPhone?: string;
  companyAddress?: string;
  collectorName?: string;
}

/**
 * Generates and prints a thermal POS ticket receipt (58mm or 80mm) via browser print dialog.
 */
export const printThermalReceipt = (
  payment: {
    idPago: number;
    nroCuota: number;
    monto: number;
    fechaPago: string;
    medioPago: number | string;
    nombreCliente: string;
    dniCliente: number | string;
    idPrestamo?: number;
    saldoRestante?: number;
    descuento?: number;
    recargo?: number;
  },
  prestamista?: Prestamista | null,
  options?: ThermalReceiptOptions
) => {
  const paperWidth = options?.paperWidth || '58mm';
  const widthPx = paperWidth === '58mm' ? '200px' : '280px';
  const fontSize = paperWidth === '58mm' ? '11px' : '13px';

  const company = prestamista?.nombreFantasia || options?.companyName || 'PRESTAPRO FINANZAS';
  const cuit = prestamista?.cuit || options?.companyCuit || '';
  const phone = prestamista?.telefono || options?.companyPhone || '';
  const address = prestamista?.direccion || options?.companyAddress || '';

  const medioPagoStr = typeof payment.medioPago === 'number' 
    ? getPaymentMethodLabel(payment.medioPago) 
    : payment.medioPago;

  const html = `
<!DOCTYPE html>
<html>
<head>
  <meta charset="utf-8">
  <title>Ticket #${payment.idPago}</title>
  <style>
    @page {
      margin: 0;
      size: ${paperWidth} auto;
    }
    body {
      font-family: 'Courier New', Courier, monospace;
      width: ${widthPx};
      margin: 0 auto;
      padding: 8px 4px;
      font-size: ${fontSize};
      line-height: 1.2;
      color: #000;
      background: #fff;
    }
    .text-center { text-align: center; }
    .text-right { text-align: right; }
    .font-bold { font-weight: bold; }
    .divider {
      border-top: 1px dashed #000;
      margin: 6px 0;
    }
    .row {
      display: flex;
      justify-content: space-between;
      margin: 2px 0;
    }
    .total-box {
      font-size: 1.2em;
      font-weight: bold;
      border: 1px solid #000;
      padding: 4px;
      margin: 6px 0;
      text-align: center;
    }
    .footer {
      font-size: 0.85em;
      text-align: center;
      margin-top: 8px;
    }
    @media print {
      body { width: 100%; margin: 0; padding: 0; }
    }
  </style>
</head>
<body>
  <div class="text-center font-bold" style="font-size: 1.15em;">
    ${company.toUpperCase()}
  </div>
  ${cuit ? `<div class="text-center">CUIT: ${cuit}</div>` : ''}
  ${phone ? `<div class="text-center">TEL: ${phone}</div>` : ''}
  ${address ? `<div class="text-center">${address}</div>` : ''}
  
  <div class="divider"></div>
  <div class="text-center font-bold">RECIBO DE PAGO OFICIAL</div>
  <div class="text-center">Nº REC-${payment.idPago.toString().padStart(6, '0')}</div>
  <div class="text-center">FECHA: ${formatDate(payment.fechaPago)}</div>
  
  <div class="divider"></div>
  <div class="row">
    <span>CLIENTE:</span>
    <span class="font-bold">${payment.nombreCliente}</span>
  </div>
  <div class="row">
    <span>DNI/CUIT:</span>
    <span>${payment.dniCliente}</span>
  </div>
  ${payment.idPrestamo ? `
  <div class="row">
    <span>CRÉDITO Nº:</span>
    <span>#${payment.idPrestamo}</span>
  </div>` : ''}
  
  <div class="divider"></div>
  <div class="row font-bold">
    <span>CONCEPTO</span>
    <span>IMPORTE</span>
  </div>
  <div class="row">
    <span>CUOTA Nº ${payment.nroCuota}</span>
    <span>${formatCurrency(payment.monto)}</span>
  </div>
  ${payment.recargo && payment.recargo > 0 ? `
  <div class="row">
    <span>RECARGO/MORA:</span>
    <span>+${formatCurrency(payment.recargo)}</span>
  </div>` : ''}
  ${payment.descuento && payment.descuento > 0 ? `
  <div class="row">
    <span>DESCUENTO:</span>
    <span>-${formatCurrency(payment.descuento)}</span>
  </div>` : ''}

  <div class="divider"></div>
  <div class="total-box">
    TOTAL: ${formatCurrency(payment.monto)}
  </div>
  <div class="row">
    <span>MEDIO DE PAGO:</span>
    <span class="font-bold">${medioPagoStr.toUpperCase()}</span>
  </div>
  ${payment.saldoRestante !== undefined ? `
  <div class="row">
    <span>SALDO PENDIENTE:</span>
    <span>${formatCurrency(payment.saldoRestante)}</span>
  </div>` : ''}

  <div class="divider"></div>
  <div class="text-center" style="margin: 6px 0;">
    <img src="https://api.qrserver.com/v1/create-qr-code/?size=90x90&margin=0&data=${encodeURIComponent(`${window.location.origin}/verify/${payment.idPago}`)}" width="70" height="70" alt="QR Verificación" style="display:block; margin:0 auto;" />
    <div style="font-size: 8px; margin-top: 2px;">Escanear para verificar comprobante</div>
  </div>

  <div class="divider"></div>
  <div class="footer">
    <p>¡Gracias por su puntualidad!</p>
    <p>Comprobante oficial verificado en PrestaPro.</p>
  </div>
</body>
</html>
`;

  const printWindow = window.open('', '_blank', 'width=350,height=600');
  if (printWindow) {
    printWindow.document.open();
    printWindow.document.write(html);
    printWindow.document.close();
    printWindow.focus();
    setTimeout(() => {
      printWindow.print();
      printWindow.close();
    }, 250);
  }
};

/**
 * Conexión directa Bluetooth ESC/POS para impresoras térmicas portátiles Android/PC
 */
export const printBluetoothESCPOSTicket = async (rawText: string): Promise<boolean> => {
  try {
    if (!('bluetooth' in navigator)) {
      console.warn('Web Bluetooth API no disponible en este dispositivo.');
      return false;
    }

    const nav = navigator as unknown as {
      bluetooth: {
        requestDevice: (opts: unknown) => Promise<{
          gatt?: {
            connect: () => Promise<{
              getPrimaryService: (s: string) => Promise<{
                getCharacteristic: (c: string) => Promise<{
                  writeValue: (b: Uint8Array) => Promise<void>;
                }>;
              }>;
            }>;
          };
        }>;
      };
    };

    const device = await nav.bluetooth.requestDevice({
      filters: [{ services: ['000018f0-0000-1000-8000-00805f9b34fb'] }],
      optionalServices: ['000018f0-0000-1000-8000-00805f9b34fb', 'e7810a71-73ae-499d-8c15-faa9aef0c3f2']
    });

    const server = await device.gatt?.connect();
    const service = await server?.getPrimaryService('000018f0-0000-1000-8000-00805f9b34fb');
    const characteristic = await service?.getCharacteristic('00002af1-0000-1000-8000-00805f9b34fb');

    const encoder = new TextEncoder();
    // ESC @ (Init) + Texto + LF + LF + LF + GS V 66 0 (Cut)
    const initCmd = new Uint8Array([0x1B, 0x40]);
    const cutCmd = new Uint8Array([0x0A, 0x0A, 0x0A, 0x1D, 0x56, 0x42, 0x00]);
    const bodyBytes = encoder.encode(rawText);

    const fullPayload = new Uint8Array(initCmd.length + bodyBytes.length + cutCmd.length);
    fullPayload.set(initCmd, 0);
    fullPayload.set(bodyBytes, initCmd.length);
    fullPayload.set(cutCmd, initCmd.length + bodyBytes.length);

    await characteristic?.writeValue(fullPayload);
    return true;
  } catch (err) {
    console.error('Error al imprimir vía Web Bluetooth:', err);
    return false;
  }
};
