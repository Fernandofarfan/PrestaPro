import React, { useState } from 'react';
import { RendicionCobradorDTO } from '../../types';
import { recibirRendicionBoveda } from '../../services/cajaService';
import { exportActaEntregaBovedaPDF } from '../../utils/pdfGenerator';
import { formatCurrency } from '../../utils/formatters';
import { ShieldCheck, Download, AlertCircle, Loader2, X, DollarSign, Smartphone } from 'lucide-react';
import { SignaturePad } from '../ui/SignaturePad';
import { getErrorMessage } from '../../utils/apiError';

interface Props {
  rendicion: RendicionCobradorDTO;
  onClose: () => void;
  onSuccess: () => void;
}

export const ActaEntregaModal: React.FC<Props> = ({ rendicion, onClose, onSuccess }) => {
  const [montoEfectivo, setMontoEfectivo] = useState<number>(rendicion.totalEfectivo);
  const [montoDigital, setMontoDigital] = useState<number>(rendicion.totalDigital);
  const [observaciones, setObservaciones] = useState<string>('');
  const [collectorSignature, setCollectorSignature] = useState<string | null>(null);
  const [supervisorSignature, setSupervisorSignature] = useState<string | null>(null);
  const [loading, setLoading] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);

  const handleConfirmarRecepcion = async (e: React.FormEvent) => {
    e.preventDefault();
    if (montoEfectivo < 0 || montoDigital < 0) {
      setError('Los montos no pueden ser negativos.');
      return;
    }

    try {
      setLoading(true);
      setError(null);
      const entrega = await recibirRendicionBoveda({
        idCobrador: rendicion.idCobrador,
        montoEfectivoRecibido: montoEfectivo,
        montoDigital: montoDigital,
        observaciones: observaciones.trim() || undefined
      });

      // Descargar automáticamente el Acta Oficial con las firmas incrustadas
      exportActaEntregaBovedaPDF(entrega, 'PrestaPro', collectorSignature, supervisorSignature);

      onSuccess();
      onClose();
    } catch (err) {
      setError(getErrorMessage(err, 'Error al procesar el traspaso a bóveda.'));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-slate-900/80 backdrop-blur-sm animate-fadeIn overflow-y-auto">
      <div className="bg-white dark:bg-slate-900 rounded-2xl shadow-2xl border border-slate-200 dark:border-slate-800 w-full max-w-xl overflow-hidden flex flex-col my-8">
        {/* Header */}
        <div className="p-6 bg-slate-900 text-white flex items-center justify-between">
          <div className="flex items-center gap-3">
            <div className="p-2.5 rounded-xl bg-emerald-500/20 text-emerald-400 border border-emerald-500/30">
              <ShieldCheck className="w-6 h-6" />
            </div>
            <div>
              <h3 className="text-lg font-bold text-white">Acta Digital de Traspaso a Bóveda</h3>
              <p className="text-xs text-slate-400">Recepción oficial, firmas táctiles y descarga de custodia</p>
            </div>
          </div>
          <button 
            onClick={onClose}
            className="text-slate-400 hover:text-white p-1 rounded-lg hover:bg-slate-800 transition"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Form Body */}
        <form onSubmit={handleConfirmarRecepcion} className="p-6 space-y-4 max-h-[80vh] overflow-y-auto">
          {error && (
            <div className="p-3 bg-rose-50 dark:bg-rose-950/30 border border-rose-200 dark:border-rose-800/50 rounded-xl flex items-center gap-2 text-rose-600 dark:text-rose-400 text-sm">
              <AlertCircle className="w-4 h-4 shrink-0" />
              <span>{error}</span>
            </div>
          )}

          {/* Info Card */}
          <div className="p-4 bg-slate-50 dark:bg-slate-800/50 border border-slate-200 dark:border-slate-800 rounded-xl space-y-2">
            <div className="flex justify-between text-sm">
              <span className="text-slate-500">Cobrador:</span>
              <span className="font-semibold text-slate-800 dark:text-slate-200">{rendicion.nombreCobrador}</span>
            </div>
            <div className="flex justify-between text-sm">
              <span className="text-slate-500">Operaciones en Ruta:</span>
              <span className="font-semibold text-slate-800 dark:text-slate-200">{rendicion.cantidadCobros} cobros</span>
            </div>
            <div className="flex justify-between text-sm">
              <span className="text-slate-500">Total Sistema Calculado:</span>
              <span className="font-bold text-emerald-600 dark:text-emerald-400">{formatCurrency(rendicion.totalCobrado)}</span>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-xs font-bold text-slate-600 dark:text-slate-300 uppercase tracking-wider mb-1">
                Efectivo Físico Contado ($)
              </label>
              <div className="relative">
                <DollarSign className="absolute left-3 top-2.5 w-4 h-4 text-slate-400" />
                <input
                  type="number"
                  step="0.01"
                  min="0"
                  value={montoEfectivo}
                  onChange={(e) => setMontoEfectivo(parseFloat(e.target.value) || 0)}
                  className="w-full pl-9 pr-3 py-2 bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl text-sm font-semibold focus:ring-2 focus:ring-emerald-500"
                  required
                />
              </div>
            </div>

            <div>
              <label className="block text-xs font-bold text-slate-600 dark:text-slate-300 uppercase tracking-wider mb-1">
                Digital / Transferencias ($)
              </label>
              <div className="relative">
                <Smartphone className="absolute left-3 top-2.5 w-4 h-4 text-slate-400" />
                <input
                  type="number"
                  step="0.01"
                  min="0"
                  value={montoDigital}
                  onChange={(e) => setMontoDigital(parseFloat(e.target.value) || 0)}
                  className="w-full pl-9 pr-3 py-2 bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl text-sm font-semibold focus:ring-2 focus:ring-emerald-500"
                />
              </div>
            </div>
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-600 dark:text-slate-300 uppercase tracking-wider mb-1">
              Observaciones / Nro Sobre de Bóveda
            </label>
            <textarea
              value={observaciones}
              onChange={(e) => setObservaciones(e.target.value)}
              placeholder="Ej: Billetes verificados. Sobre #104 sellado en tesorería."
              rows={2}
              className="w-full px-3 py-2 bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 rounded-xl text-sm focus:ring-2 focus:ring-emerald-500"
            />
          </div>

          {/* Touch Signatures Section */}
          <div className="space-y-3 pt-2">
            <h4 className="text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider">
              Firmas Digitales Táctiles (Opcional)
            </h4>
            <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
              <SignaturePad
                label={`Firma: ${rendicion.nombreCobrador}`}
                onSignatureChange={setCollectorSignature}
                height={100}
              />
              <SignaturePad
                label="Firma: Supervisor Receptor"
                onSignatureChange={setSupervisorSignature}
                height={100}
              />
            </div>
          </div>

          <div className="p-3 bg-amber-50 dark:bg-amber-950/30 border border-amber-200 dark:border-amber-800/50 rounded-xl text-xs text-amber-800 dark:text-amber-300">
            Al confirmar, se generará el <strong>Acta de Traspaso con Hash Criptográfico SHA-256</strong> y las firmas incrustadas, y el saldo del cobrador quedará descargado en cero.
          </div>

          {/* Actions */}
          <div className="flex gap-3 pt-2">
            <button
              type="button"
              onClick={onClose}
              className="flex-1 px-4 py-2.5 border border-slate-200 dark:border-slate-700 rounded-xl text-sm font-medium text-slate-700 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800 transition"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={loading}
              className="flex-1 px-4 py-2.5 bg-emerald-600 hover:bg-emerald-700 text-white rounded-xl text-sm font-bold shadow-lg shadow-emerald-600/30 flex items-center justify-center gap-2 transition disabled:opacity-50"
            >
              {loading ? (
                <>
                  <Loader2 className="w-4 h-4 animate-spin" />
                  Emitiendo Acta...
                </>
              ) : (
                <>
                  <Download className="w-4 h-4" />
                  Confirmar y Emitir Acta
                </>
              )}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};

