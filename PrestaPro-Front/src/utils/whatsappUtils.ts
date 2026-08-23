import { formatCurrency, formatDate } from './formatters';

export interface WhatsAppReminderData {
  telefono: string;
  nombreCliente: string;
  nroCuota: number;
  monto: number;
  fechaVencimiento: string;
  idPrestamo?: number;
  aliasCbu?: string;
  nombreEmpresa?: string;
}

export interface WhatsAppPaymentData {
  telefono: string;
  nombreCliente: string;
  nroCuota: number;
  monto: number;
  idPago: number;
  idPrestamo?: number;
  nombreEmpresa?: string;
}

/**
 * Cleans and formats Argentine phone numbers for WhatsApp api (wa.me)
 */
export const formatWhatsAppNumber = (phone: string): string => {
  let cleaned = phone.replace(/\D/g, '');
  if (!cleaned) return '';
  
  // If local Argentine number (e.g. 11XXXXXXXX or 351XXXXXXX)
  if (cleaned.length === 10) {
    cleaned = '549' + cleaned;
  } else if (cleaned.startsWith('54') && !cleaned.startsWith('549') && cleaned.length === 12) {
    cleaned = '549' + cleaned.slice(2);
  }
  return cleaned;
};

/**
 * Generates a WhatsApp direct chat URL with a pre-filled message
 */
export const createWhatsAppUrl = (phone: string, message: string): string => {
  const formattedPhone = formatWhatsAppNumber(phone);
  const encodedMsg = encodeURIComponent(message);
  return formattedPhone 
    ? `https://wa.me/${formattedPhone}?text=${encodedMsg}`
    : `https://wa.me/?text=${encodedMsg}`;
};

/**
 * Builds a friendly reminder for upcoming due date
 */
export const sendUpcomingDueReminder = (data: WhatsAppReminderData) => {
  const company = data.nombreEmpresa || 'PrestaPro';
  const msg = `Hola *${data.nombreCliente}*! 👋 Le recordamos desde *${company}* que su cuota *Nº ${data.nroCuota}* ${data.idPrestamo ? `(Crédito #${data.idPrestamo})` : ''} por un importe de *${formatCurrency(data.monto)}* vence el *${formatDate(data.fechaVencimiento)}*.\n\n` +
    (data.aliasCbu ? `💳 *Datos para transferir:*\nAlias/CBU: \`${data.aliasCbu}\`\n\n` : '') +
    `Por favor, envíenos el comprobante una vez realizado el pago. ¡Muchas gracias!`;
  
  const url = createWhatsAppUrl(data.telefono, msg);
  window.open(url, '_blank');
};

/**
 * Builds an overdue payment reminder (mora)
 */
export const sendOverdueNotice = (data: WhatsAppReminderData & { diasAtraso?: number }) => {
  const company = data.nombreEmpresa || 'PrestaPro';
  const msg = `Estimado/a *${data.nombreCliente}*,\nLe informamos desde *${company}* que registra un saldo pendiente de *${formatCurrency(data.monto)}* correspondiente a la cuota *Nº ${data.nroCuota}* con fecha de vencimiento ${formatDate(data.fechaVencimiento)}${data.diasAtraso ? ` (${data.diasAtraso} días de atraso)` : ''}.\n\n` +
    `Le solicitamos regularizar a la brevedad para evitar recargos adicionales.\n` +
    (data.aliasCbu ? `💳 *Alias/CBU de pago:* \`${data.aliasCbu}\`\n\n` : '') +
    `Quedamos a su disposición para coordinar. ¡Saludos cordiales!`;

  const url = createWhatsAppUrl(data.telefono, msg);
  window.open(url, '_blank');
};

/**
 * Builds payment confirmation message
 */
export const sendPaymentConfirmation = (data: WhatsAppPaymentData) => {
  const company = data.nombreEmpresa || 'PrestaPro';
  const msg = `¡Hola *${data.nombreCliente}*! ✅ Hemos registrado con éxito su pago de *${formatCurrency(data.monto)}* para la cuota *Nº ${data.nroCuota}* ${data.idPrestamo ? `(Crédito #${data.idPrestamo})` : ''}.\n\n` +
    `🧾 *Comprobante Oficial:* Nº REC-${data.idPago.toString().padStart(6, '0')}\n\n` +
    `¡Muchas gracias por su confianza y puntualidad con *${company}*! 👍`;

  const url = createWhatsAppUrl(data.telefono, msg);
  window.open(url, '_blank');
};

/**
 * Builds a payment request with instant checkout link
 */
export const sendPaymentLinkWhatsApp = (data: WhatsAppReminderData & { linkPago: string }) => {
  const company = data.nombreEmpresa || 'PrestaPro';
  const msg = `¡Hola *${data.nombreCliente}*! 💳 Desde *${company}* le compartimos el link de pago para su cuota *Nº ${data.nroCuota}* por *${formatCurrency(data.monto)}*:\n\n` +
    `🔗 *Pagar Online aquí:* ${data.linkPago}\n\n` +
    `Acepta débito, transferencias y dinero en cuenta. ¡Muchas gracias!`;

  const url = createWhatsAppUrl(data.telefono, msg);
  window.open(url, '_blank');
};

/**
 * Generates an official Meta / WhatsApp Cloud API JSON payload for automated webhook/bot dispatching
 */
export const generateWhatsAppCloudApiPayload = (
  templateName: 'recordatorio_vencimiento' | 'aviso_mora' | 'recibo_pago',
  recipientPhone: string,
  parameters: string[]
) => {
  return {
    messaging_product: 'whatsapp',
    recipient_type: 'individual',
    to: formatWhatsAppNumber(recipientPhone),
    type: 'template',
    template: {
      name: templateName,
      language: { code: 'es_AR' },
      components: [
        {
          type: 'body',
          parameters: parameters.map(p => ({ type: 'text', text: p }))
        }
      ]
    }
  };
};

