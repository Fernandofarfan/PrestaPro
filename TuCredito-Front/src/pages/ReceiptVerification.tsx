import React from 'react';
import { useParams, Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { 
  ShieldCheck, 
  CheckCircle2, 
  AlertCircle, 
  Calendar, 
  User, 
  Building2, 
  CreditCard, 
  DollarSign, 
  Printer, 
  ExternalLink,
  ArrowLeft,
  Lock
} from 'lucide-react';
import { verifyReceipt } from '../services/portalService';
import { formatCurrency, formatDate } from '../utils/formatters';
import { ReceiptVerificationDTO } from '../types';

export function ReceiptVerification() {
  const { idPago } = useParams<{ idPago: string }>();
  const paymentId = parseInt(idPago || '0', 10);

  const { data: receipt, isLoading, isError } = useQuery<ReceiptVerificationDTO>({
    queryKey: ['verifyReceipt', paymentId],
    queryFn: () => verifyReceipt(paymentId),
    enabled: paymentId > 0,
    retry: 1
  });

  return (
    <div className="min-h-screen bg-background text-main flex flex-col items-center justify-center p-4 selection:bg-primary-500/30">
      {/* Brand Top Header */}
      <div className="mb-6 flex items-center space-x-2.5">
        <div className="w-9 h-9 rounded-xl bg-gradient-to-tr from-primary-600 to-indigo-500 flex items-center justify-center shadow-lg shadow-primary-500/20 text-white font-extrabold text-base">
          P
        </div>
        <div>
          <span className="text-xl font-black tracking-tight text-main">PrestaPro</span>
          <span className="text-[10px] block uppercase tracking-widest text-primary-400 font-bold">Verificación Oficial</span>
        </div>
      </div>

      {isLoading ? (
        <div className="w-full max-w-md bg-surface border border-border rounded-3xl p-10 text-center space-y-4 shadow-2xl animate-pulse">
          <div className="w-16 h-16 rounded-full bg-primary-500/20 mx-auto animate-spin flex items-center justify-center">
            <Lock className="w-6 h-6 text-primary-400" />
          </div>
          <h2 className="text-base font-bold text-main">Consultando Libro de Asientos...</h2>
          <p className="text-xs text-muted">Verificando firma digital y autenticidad del comprobante en la red.</p>
        </div>
      ) : isError || !receipt || !receipt.valido ? (
        <div className="w-full max-w-md bg-surface border border-red-500/30 rounded-3xl p-8 text-center space-y-5 shadow-2xl">
          <div className="w-16 h-16 rounded-2xl bg-red-500/10 border border-red-500/30 text-red-400 mx-auto flex items-center justify-center">
            <AlertCircle className="w-8 h-8" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-main">Comprobante No Encontrado</h2>
            <p className="text-xs text-muted mt-1 leading-relaxed">
              No existe ningún registro de cobro emitido con el identificador #{paymentId} o el comprobante no es auténtico.
            </p>
          </div>
          <div className="pt-2">
            <Link
              to="/portal"
              className="inline-flex items-center space-x-2 px-5 py-2.5 bg-surfaceHighlight hover:bg-border text-main rounded-xl text-xs font-bold transition-all"
            >
              <ArrowLeft className="w-4 h-4" />
              <span>Ir al Portal de Clientes</span>
            </Link>
          </div>
        </div>
      ) : (
        <div className="w-full max-w-lg bg-surface border border-border rounded-3xl shadow-2xl overflow-hidden animate-fade-in">
          {/* Official Verification Badge Banner */}
          <div className="bg-gradient-to-r from-emerald-600 to-teal-600 p-6 text-white text-center relative">
            <div className="w-12 h-12 rounded-full bg-white/20 backdrop-blur-md mx-auto flex items-center justify-center mb-2 shadow-inner">
              <ShieldCheck className="w-7 h-7 text-white" />
            </div>
            <span className="inline-flex items-center space-x-1.5 px-3 py-1 rounded-full bg-white/20 text-white font-black text-[11px] uppercase tracking-wider mb-1">
              <CheckCircle2 className="w-3.5 h-3.5" />
              <span>Comprobante Oficial Verificado</span>
            </span>
            <h2 className="text-2xl font-black tracking-tight mt-1">{receipt.numeroComprobante}</h2>
            <p className="text-xs text-white/80">Transacción asentada formalmente y sin observaciones</p>
          </div>

          {/* Body Content */}
          <div className="p-6 md:p-8 space-y-6">
            {/* Amount Box */}
            <div className="bg-surfaceHighlight border border-border rounded-2xl p-4 text-center">
              <span className="text-[11px] font-bold uppercase tracking-wider text-muted">Monto Cobrado y Acreditado</span>
              <div className="text-3xl font-black text-main mt-1">
                {formatCurrency(receipt.monto, receipt.moneda)}
              </div>
              <span className="text-[11px] text-emerald-400 font-semibold mt-0.5 inline-block">
                Estado: {receipt.estado.toUpperCase()}
              </span>
            </div>

            {/* Details Grid */}
            <div className="space-y-3.5 text-xs">
              <div className="flex items-center justify-between py-2 border-b border-border">
                <span className="text-muted flex items-center gap-1.5">
                  <User className="w-4 h-4 text-primary-400" />
                  <span>Titular / Prestatario:</span>
                </span>
                <span className="font-bold text-main text-right">
                  {receipt.prestatarioNombre} (DNI {receipt.prestatarioDni})
                </span>
              </div>

              <div className="flex items-center justify-between py-2 border-b border-border">
                <span className="text-muted flex items-center gap-1.5">
                  <Building2 className="w-4 h-4 text-primary-400" />
                  <span>Entidad Emisora:</span>
                </span>
                <span className="font-bold text-main text-right">
                  {receipt.prestamistaNombre}
                </span>
              </div>

              {receipt.prestamistaCuit && (
                <div className="flex items-center justify-between py-2 border-b border-border">
                  <span className="text-muted">CUIT Emisor:</span>
                  <span className="font-medium text-main">{receipt.prestamistaCuit}</span>
                </div>
              )}

              <div className="flex items-center justify-between py-2 border-b border-border">
                <span className="text-muted flex items-center gap-1.5">
                  <CreditCard className="w-4 h-4 text-primary-400" />
                  <span>Operación de Crédito:</span>
                </span>
                <span className="font-bold text-main">
                  Préstamo #{receipt.idPrestamo} • Cuota #{receipt.nroCuota}{receipt.totalCuotas ? `/${receipt.totalCuotas}` : ''}
                </span>
              </div>

              <div className="flex items-center justify-between py-2 border-b border-border">
                <span className="text-muted flex items-center gap-1.5">
                  <Calendar className="w-4 h-4 text-primary-400" />
                  <span>Fecha de Pago:</span>
                </span>
                <span className="font-medium text-main">{formatDate(receipt.fechaPago)}</span>
              </div>

              <div className="flex items-center justify-between py-2 border-b border-border">
                <span className="text-muted">Medio de Pago:</span>
                <span className="font-bold text-main">{receipt.medioPago}</span>
              </div>

              <div className="flex items-center justify-between py-2">
                <span className="text-muted">Saldo Pendiente de Cuota:</span>
                <span className="font-bold text-main">
                  {receipt.saldoRestante <= 0 ? (
                    <span className="text-emerald-400 font-bold">Cuota 100% Saldada</span>
                  ) : (
                    formatCurrency(receipt.saldoRestante, receipt.moneda)
                  )}
                </span>
              </div>
            </div>

            {/* Action Bar */}
            <div className="pt-2 flex items-center gap-3">
              <button
                onClick={() => window.print()}
                className="w-full py-3 bg-surfaceHighlight hover:bg-border text-main font-bold text-xs rounded-xl border border-border transition-all flex items-center justify-center space-x-2"
              >
                <Printer className="w-4 h-4" />
                <span>Imprimir / Guardar Comprobante</span>
              </button>
            </div>

            <div className="text-center text-[10px] text-muted space-y-1">
              <p>Emitido por la plataforma PrestaPro Financial SaaS.</p>
              <p>Verificado en tiempo real con firma y registro de auditoría digital.</p>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
