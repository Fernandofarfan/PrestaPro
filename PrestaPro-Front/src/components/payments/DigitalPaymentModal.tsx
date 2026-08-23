import React, { useState, useEffect } from 'react';
import { X, QrCode, Copy, Check, ExternalLink, MessageCircle, RefreshCw, ShieldCheck } from 'lucide-react';
import { createPaymentPreference, GeneratePaymentLinkResponse } from '../../services/checkoutService';
import { formatCurrency } from '../../utils/formatters';
import { createWhatsAppUrl } from '../../utils/whatsappUtils';

interface DigitalPaymentModalProps {
  isOpen: boolean;
  onClose: () => void;
  idCuota: number;
  idPrestamo: number;
  nroCuota: number;
  monto: number;
  moneda: string;
  nombreCliente: string;
  telefonoCliente?: string;
}

export const DigitalPaymentModal: React.FC<DigitalPaymentModalProps> = ({
  isOpen,
  onClose,
  idCuota,
  idPrestamo,
  nroCuota,
  monto,
  moneda,
  nombreCliente,
  telefonoCliente
}) => {
  const [data, setData] = useState<GeneratePaymentLinkResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [copied, setCopied] = useState(false);

  useEffect(() => {
    if (isOpen && idCuota > 0) {
      setLoading(true);
      createPaymentPreference({
        idCuota,
        idPrestamo,
        monto,
        moneda
      })
        .then(res => setData(res))
        .catch(err => console.error('Error generating checkout preference:', err))
        .finally(() => setLoading(false));
    }
  }, [isOpen, idCuota, idPrestamo, monto, moneda]);

  const handleCopyLink = () => {
    if (data?.checkoutUrl) {
      navigator.clipboard.writeText(data.checkoutUrl);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    }
  };

  const handleSendWhatsApp = () => {
    if (!data) return;
    const msg = `Hola *${nombreCliente}*! 👋 Le enviamos su enlace de pago para la cuota *Nº ${nroCuota}* (Crédito #${idPrestamo}) por *${formatCurrency(monto, moneda)}*:\n\n🔗 ${data.checkoutUrl}\n\nPuede abonar con tarjeta de débito, crédito o dinero en cuenta de Mercado Pago con acreditación instantánea. ¡Muchas gracias!`;
    const url = createWhatsAppUrl(telefonoCliente || '', msg);
    window.open(url, '_blank');
  };

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm animate-fade-in">
      <div className="w-full max-w-md bg-surface border border-border rounded-2xl shadow-2xl overflow-hidden">
        {/* Header */}
        <div className="p-4 border-b border-border bg-surfaceHighlight/50 flex items-center justify-between">
          <div className="flex items-center space-x-2.5">
            <div className="p-2 rounded-xl bg-primary-500/20 text-primary-400">
              <QrCode className="w-5 h-5" />
            </div>
            <div>
              <h3 className="text-base font-bold text-main">Cobro Digital & QR</h3>
              <p className="text-xs text-muted">Cuota #{nroCuota} • Préstamo #{idPrestamo}</p>
            </div>
          </div>
          <button
            onClick={onClose}
            className="p-1.5 text-muted hover:text-main rounded-lg hover:bg-surfaceHighlight transition-colors"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Body */}
        <div className="p-5 space-y-4 text-center">
          {loading ? (
            <div className="py-12 flex flex-col items-center justify-center space-y-3">
              <RefreshCw className="w-8 h-8 text-primary-500 animate-spin" />
              <p className="text-sm text-muted">Generando enlace y QR dinámico...</p>
            </div>
          ) : data ? (
            <>
              {/* QR Box */}
              <div className="mx-auto w-48 h-48 bg-white p-3 rounded-2xl border-2 border-primary-500/30 shadow-lg flex flex-col items-center justify-center">
                {/* SVG Mock of high density QR with MercadoPago badge */}
                <div className="relative w-full h-full flex items-center justify-center">
                  <img 
                    src={`https://api.qrserver.com/v1/create-qr-code/?size=180x180&data=${encodeURIComponent(data.checkoutUrl)}`}
                    alt="QR de Pago"
                    className="w-full h-full object-contain rounded-lg"
                  />
                </div>
              </div>

              <div>
                <div className="text-xs font-semibold text-muted uppercase tracking-wider">Importe a Cobrar</div>
                <div className="text-2xl font-extrabold text-main mt-0.5">
                  {formatCurrency(monto, moneda)}
                </div>
                <p className="text-xs text-muted mt-1">Cliente: <span className="font-semibold text-main">{nombreCliente}</span></p>
              </div>

              {/* Link Box */}
              <div className="p-2.5 bg-surfaceHighlight rounded-xl border border-border flex items-center justify-between text-xs">
                <span className="truncate text-muted mr-2 font-mono">{data.checkoutUrl}</span>
                <button
                  onClick={handleCopyLink}
                  className="px-2.5 py-1.5 bg-surface hover:bg-surfaceHighlight border border-border rounded-lg text-main font-semibold flex items-center space-x-1 shrink-0 transition-colors"
                >
                  {copied ? <Check className="w-3.5 h-3.5 text-secondary-400" /> : <Copy className="w-3.5 h-3.5 text-muted" />}
                  <span>{copied ? 'Copiado' : 'Copiar'}</span>
                </button>
              </div>

              {/* Action Buttons */}
              <div className="grid grid-cols-2 gap-2.5 pt-2">
                <button
                  onClick={handleSendWhatsApp}
                  className="py-2.5 px-3 bg-emerald-600 hover:bg-emerald-500 text-white rounded-xl font-semibold text-xs flex items-center justify-center space-x-1.5 transition-all shadow-lg shadow-emerald-600/20"
                >
                  <MessageCircle className="w-4 h-4" />
                  <span>WhatsApp</span>
                </button>

                <a
                  href={data.checkoutUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="py-2.5 px-3 bg-primary-600 hover:bg-primary-500 text-white rounded-xl font-semibold text-xs flex items-center justify-center space-x-1.5 transition-all shadow-lg shadow-primary-500/20"
                >
                  <ExternalLink className="w-4 h-4" />
                  <span>Pagar Ahora</span>
                </a>
              </div>

              <div className="flex items-center justify-center space-x-1.5 text-[11px] text-muted pt-1">
                <ShieldCheck className="w-3.5 h-3.5 text-secondary-400" />
                <span>Conciliación automática por Webhook una vez abonado</span>
              </div>
            </>
          ) : (
            <p className="text-sm text-muted">No se pudo generar la pasarela de pago.</p>
          )}
        </div>
      </div>
    </div>
  );
};
