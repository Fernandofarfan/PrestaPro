import React, { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { X, QrCode, Copy, Check, Zap, ShieldCheck, RefreshCw } from 'lucide-react';
import { generarCobroOnline, simularPagoOnline } from '../../services/onlinePaymentService';
import { GenerarCobroOnlineResponseDTO, Cuota } from '../../types';
import { formatCurrency } from '../../utils/formatters';
import { getErrorMessage } from '../../utils/apiError';
import { useToast } from '../../context/ToastContext';

interface OnlinePaymentModalProps {
  isOpen: boolean;
  onClose: () => void;
  cuota: Cuota;
  loanId?: number;
  onPaymentCompleted?: () => void;
}

export const OnlinePaymentModal: React.FC<OnlinePaymentModalProps> = ({
  isOpen,
  onClose,
  cuota,
  loanId,
  onPaymentCompleted,
}) => {
  const { addToast } = useToast();
  const queryClient = useQueryClient();
  const [copied, setCopied] = useState(false);
  const [paymentData, setPaymentData] = useState<GenerarCobroOnlineResponseDTO | null>(null);

  const generateMutation = useMutation({
    mutationFn: () => generarCobroOnline({
      idCuota: cuota.idCuota,
      monto: cuota.saldoPendiente || cuota.monto,
      concepto: `Cuota #${cuota.nroCuota} Préstamo #${loanId || cuota.idPrestamo}`
    }),
    onSuccess: (data) => {
      setPaymentData(data);
    },
    onError: (err) => {
      addToast(getErrorMessage(err, 'Error al generar el link de cobro online'), 'error');
    }
  });

  const simularMutation = useMutation({
    mutationFn: () => simularPagoOnline(
      cuota.idCuota,
      cuota.saldoPendiente || cuota.monto,
      'MercadoPago',
      paymentData?.externalReference
    ),
    onSuccess: (res) => {
      if (res.exitoso) {
        addToast('¡Pago procesado exitosamente y conciliado en Caja!', 'success');
        queryClient.invalidateQueries({ queryKey: ['loan'] });
        queryClient.invalidateQueries({ queryKey: ['loans'] });
        queryClient.invalidateQueries({ queryKey: ['cash-summary'] });
        queryClient.invalidateQueries({ queryKey: ['dashboard'] });
        if (onPaymentCompleted) onPaymentCompleted();
        onClose();
      } else {
        addToast(res.mensaje || 'No se pudo procesar el pago simulado', 'error');
      }
    },
    onError: (err) => {
      addToast(getErrorMessage(err, 'Error al simular pago por webhook'), 'error');
    }
  });

  const { mutate: generarCobro } = generateMutation;
  const idCuota = cuota?.idCuota;

  React.useEffect(() => {
    if (isOpen && idCuota) {
      setPaymentData(null);
      generarCobro();
    }
  }, [isOpen, idCuota, generarCobro]);

  if (!isOpen) return null;

  const monto = cuota.saldoPendiente || cuota.monto;
  const qrUrl = paymentData
    ? `https://api.qrserver.com/v1/create-qr-code/?size=240x240&margin=1&data=${encodeURIComponent(paymentData.qrCodeContent)}`
    : '';

  const copyLink = () => {
    if (!paymentData) return;
    navigator.clipboard.writeText(paymentData.paymentLink);
    setCopied(true);
    addToast('Enlace de pago copiado al portapapeles', 'info');
    setTimeout(() => setCopied(false), 2500);
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/70 backdrop-blur-xs animate-in fade-in duration-150">
      <div className="w-full max-w-md bg-surface border border-border rounded-2xl shadow-2xl overflow-hidden flex flex-col">
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-border bg-surfaceHighlight/50">
          <div className="flex items-center space-x-3">
            <div className="p-2 rounded-xl bg-blue-500/10 text-blue-400">
              <QrCode className="w-5 h-5" />
            </div>
            <div>
              <h3 className="text-base font-bold text-main">Cobro Online & QR Interoperable</h3>
              <p className="text-xs text-muted">Cuota #{cuota.nroCuota} • Préstamo #{loanId || cuota.idPrestamo}</p>
            </div>
          </div>
          <button onClick={onClose} className="p-1.5 rounded-lg text-muted hover:text-main hover:bg-surfaceHighlight">
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Content */}
        <div className="p-6 space-y-5 text-center">
          {/* Amount Badge */}
          <div className="p-3.5 rounded-xl bg-surfaceHighlight/40 border border-border inline-block w-full">
            <span className="text-xs text-muted uppercase font-medium">Monto a Cobrar</span>
            <div className="text-2xl font-black text-emerald-400 mt-0.5">{formatCurrency(monto)}</div>
          </div>

          {/* QR Container */}
          <div className="flex flex-col items-center justify-center p-4 rounded-2xl bg-white border border-slate-200 shadow-inner w-56 h-56 mx-auto">
            {generateMutation.isPending ? (
              <RefreshCw className="w-8 h-8 text-indigo-600 animate-spin" />
            ) : qrUrl ? (
              <img src={qrUrl} alt="QR de Pago" className="w-48 h-48 rounded-lg" />
            ) : (
              <QrCode className="w-12 h-12 text-slate-400" />
            )}
          </div>

          <p className="text-xs text-muted">
            El cliente puede escanear este código QR con cualquier billetera virtual (Mercado Pago, Modo, Cuenta DNI, BNA+) o transferencia bancaria.
          </p>

          {/* Actions */}
          <div className="space-y-2 pt-1">
            <button
              onClick={copyLink}
              disabled={!paymentData}
              className="w-full flex items-center justify-center space-x-2 px-4 py-2.5 rounded-xl bg-surfaceHighlight hover:bg-surfaceHighlight/80 border border-border text-xs font-semibold text-main transition-colors"
            >
              {copied ? <Check className="w-4 h-4 text-emerald-400" /> : <Copy className="w-4 h-4 text-primary-400" />}
              <span>{copied ? '¡Enlace Copiado!' : 'Copiar Enlace de Pago Web'}</span>
            </button>

            {/* Simulated Webhook Trigger */}
            <div className="pt-2 border-t border-border/60">
              <button
                onClick={() => simularMutation.mutate()}
                disabled={simularMutation.isPending || !paymentData}
                className="w-full flex items-center justify-center space-x-2 px-4 py-2.5 rounded-xl bg-gradient-to-r from-blue-600 to-indigo-600 hover:from-blue-500 hover:to-indigo-500 text-white text-xs font-bold shadow-lg shadow-blue-600/20 transition-all"
              >
                {simularMutation.isPending ? (
                  <RefreshCw className="w-4 h-4 animate-spin" />
                ) : (
                  <Zap className="w-4 h-4 text-amber-300" />
                )}
                <span>Simular Impacto de Pago (Webhook IPN)</span>
              </button>
              <span className="text-[10px] text-muted block mt-1.5">
                Simula la confirmación instantánea de la pasarela y asienta la cuota en Caja
              </span>
            </div>
          </div>
        </div>

        {/* Footer */}
        <div className="flex items-center justify-between px-6 py-3 border-t border-border bg-surfaceHighlight/30 text-xs text-muted">
          <span className="flex items-center text-[11px]">
            <ShieldCheck className="w-3.5 h-3.5 text-emerald-400 mr-1" /> Conciliación automática segura
          </span>
          <button onClick={onClose} className="text-muted hover:text-main font-medium">
            Cerrar
          </button>
        </div>
      </div>
    </div>
  );
};
