import { useState } from 'react';
import { 
  X, 
  FileSpreadsheet, 
  CheckCircle2, 
  AlertTriangle, 
  HelpCircle, 
  Sparkles, 
  CheckCheck,
  RefreshCw,
  DollarSign
} from 'lucide-react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { getBorrowers } from '../../services/borrowerService';
import { getLoansByFilter } from '../../services/loanService';
import { registrarPagoCascada } from '../../services/paymentService';
import { useToast } from '../../context/ToastContext';
import { formatCurrency } from '../../utils/formatters';

interface BankRecord {
  id: string;
  fecha: string;
  monto: number;
  referencia: string;
  dniDetectado?: number;
  nombreDetectado?: string;
  prestamoId?: number;
  coincidencia: 'exacta' | 'parcial' | 'ninguna';
  seleccionado: boolean;
}

interface BankReconciliationModalProps {
  isOpen: boolean;
  onClose: () => void;
}

export function BankReconciliationModal({ isOpen, onClose }: BankReconciliationModalProps) {
  const { addToast } = useToast();
  const queryClient = useQueryClient();
  const [pasteText, setPasteText] = useState('');
  const [records, setRecords] = useState<BankRecord[]>([]);
  const [isProcessing, setIsProcessing] = useState(false);

  const { data: borrowers = [] } = useQuery({
    queryKey: ['borrowersListConciliation'],
    queryFn: () => getBorrowers(),
    enabled: isOpen,
  });

  const { data: activeLoans = [] } = useQuery({
    queryKey: ['activeLoansConciliation'],
    queryFn: () => getLoansByFilter({ estado: 1 }), // Solo préstamos activos
    enabled: isOpen,
  });

  if (!isOpen) return null;

  const handleParseText = () => {
    if (!pasteText.trim()) {
      addToast('Por favor ingrese o pegue las líneas del extracto bancario.', 'warning');
      return;
    }

    const lines = pasteText.split('\n').filter(l => l.trim().length > 0);
    const parsed: BankRecord[] = [];

    lines.forEach((line, index) => {
      // Split by commas, tabs or semicolons
      const parts = line.split(/[,\t;]/).map(p => p.trim());
      
      let fecha = new Date().toISOString().split('T')[0];
      let monto = 0;
      const referencia = line;
      let dni: number | undefined = undefined;
      let nombre: string | undefined = undefined;

      // Simple regex parser
      for (const part of parts) {
        // Extract DNI (7-8 digits)
        const dniMatch = part.match(/\b\d{7,8}\b/);
        if (dniMatch && !dni) {
          dni = parseInt(dniMatch[0]);
        }

        // Extract Monto
        const cleanPart = part.replace(/[$.\s]/g, '').replace(',', '.');
        const num = parseFloat(cleanPart);
        if (!isNaN(num) && num > 100 && monto === 0 && !part.match(/^\d{4}-\d{2}-\d{2}$/)) {
          monto = num;
        }

        // Extract Date (YYYY-MM-DD or DD/MM/YYYY)
        if (part.match(/^\d{4}-\d{2}-\d{2}$/) || part.match(/^\d{2}\/\d{2}\/\d{4}$/)) {
          fecha = part;
        }
      }

      // If no DNI in parts, search in full line
      if (!dni) {
        const dniMatchFull = line.match(/\b\d{7,8}\b/);
        if (dniMatchFull) {
          dni = parseInt(dniMatchFull[0]);
        }
      }

      // If no amount extracted, look for first numeric amount
      if (monto === 0) {
        const amountMatch = line.match(/\b\d+([.,]\d{1,2})?\b/);
        if (amountMatch) {
          monto = parseFloat(amountMatch[0].replace(',', '.'));
        }
      }

      // Find matching borrower in active database
      let matchType: 'exacta' | 'parcial' | 'ninguna' = 'ninguna';
      let matchingLoanId: number | undefined = undefined;

      if (dni) {
        const borrower = borrowers.find(b => b.dni === dni);
        if (borrower) {
          nombre = `${borrower.nombre} ${borrower.apellido}`.trim();
          const loan = activeLoans.find(l => l.dniPrestatario === dni);
          if (loan) {
            matchingLoanId = loan.idPrestamo;
            matchType = monto > 0 ? 'exacta' : 'parcial';
          } else {
            matchType = 'parcial';
          }
        }
      } else {
        // Search by name match
        for (const b of borrowers) {
          const fullName = `${b.nombre} ${b.apellido}`.toLowerCase();
          const lineaNormalizada = line.toLowerCase();
          if (lineaNormalizada.includes(fullName) || (b.apellido.length > 3 && lineaNormalizada.includes(b.apellido.toLowerCase()))) {
            dni = b.dni;
            nombre = `${b.nombre} ${b.apellido}`.trim();
            const loan = activeLoans.find(l => l.dniPrestatario === b.dni);
            matchingLoanId = loan?.idPrestamo;
            matchType = matchingLoanId ? 'exacta' : 'parcial';
            break;
          }
        }
      }

      parsed.push({
        id: `rec-${index}-${Date.now()}`,
        fecha,
        monto: monto > 0 ? monto : 5000,
        referencia: referencia.slice(0, 70),
        dniDetectado: dni,
        nombreDetectado: nombre,
        prestamoId: matchingLoanId,
        coincidencia: matchType,
        seleccionado: matchType === 'exacta'
      });
    });

    setRecords(parsed);
    addToast(`Se procesaron ${parsed.length} transferencias del extracto.`, 'success');
  };

  const handleToggleSelect = (id: string) => {
    setRecords(prev => prev.map(r => r.id === id ? { ...r, seleccionado: !r.seleccionado } : r));
  };

  const handleSelectAll = (select: boolean) => {
    setRecords(prev => prev.map(r => r.coincidencia === 'exacta' ? { ...r, seleccionado: select } : r));
  };

  const handleReconcileBatch = async () => {
    const selectedToReconcile = records.filter(r => r.seleccionado && r.prestamoId && r.monto > 0);
    if (selectedToReconcile.length === 0) {
      addToast('No hay transferencias coincidentes seleccionadas para registrar.', 'warning');
      return;
    }

    setIsProcessing(true);
    let successCount = 0;
    let errorCount = 0;

    for (const rec of selectedToReconcile) {
      try {
        await registrarPagoCascada({
          idPrestamo: rec.prestamoId!,
          montoTotal: rec.monto,
          idMedioPago: 2, // 2 = Transferencia Bancaria
          fechaPago: rec.fecha.includes('/') ? new Date().toISOString().split('T')[0] : rec.fecha,
          observaciones: `Conciliación Bancaria Automática: ${rec.referencia}`
        });
        successCount++;
      } catch {
        errorCount++;
      }
    }

    setIsProcessing(false);
    queryClient.invalidateQueries({ queryKey: ['payments'] });
    queryClient.invalidateQueries({ queryKey: ['loans'] });
    queryClient.invalidateQueries({ queryKey: ['cajaResumen'] });

    addToast(`Conciliación completada: ${successCount} cobros registrados exitosamente.${errorCount > 0 ? ` (${errorCount} con error)` : ''}`, 'success');
    onClose();
  };

  const totalExactas = records.filter(r => r.coincidencia === 'exacta').length;
  const totalMontoSeleccionado = records.filter(r => r.seleccionado).reduce((acc, r) => acc + r.monto, 0);

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/70 backdrop-blur-sm animate-in fade-in duration-200">
      <div className="bg-surface border border-border rounded-2xl w-full max-w-4xl max-h-[90vh] flex flex-col shadow-2xl overflow-hidden">
        
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-border bg-surfaceHighlight/40">
          <div className="flex items-center gap-3">
            <div className="p-2.5 rounded-xl bg-primary-500/10 border border-primary-500/30 text-primary-400">
              <FileSpreadsheet className="w-5 h-5" />
            </div>
            <div>
              <h3 className="text-base font-bold text-main">Conciliación Bancaria Automática</h3>
              <p className="text-xs text-muted">Carga tu extracto de banco / Mercado Pago para cruzar cobros con cuotas en 1-click</p>
            </div>
          </div>
          <button 
            onClick={onClose}
            className="p-1.5 rounded-lg text-muted hover:text-main hover:bg-surfaceHighlight transition-colors"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Body */}
        <div className="p-6 overflow-y-auto flex-1 space-y-5">
          {records.length === 0 ? (
            <div className="space-y-4">
              <div className="p-4 rounded-xl bg-primary-500/5 border border-primary-500/20 text-xs text-muted space-y-1">
                <p className="font-semibold text-main flex items-center gap-1.5">
                  <Sparkles className="w-4 h-4 text-primary-400" />
                  Instrucciones de Importación Rápida
                </p>
                <p>Pega aquí las filas de tu extracto bancario en formato texto o CSV. El motor inteligente detectará automáticamente el DNI, Nombre y Monto de cada transferencia.</p>
                <p className="font-mono text-[11px] text-primary-400/90 pt-1">Ejemplo: 2026-08-23, 15000, 38123456, PEREZ JUAN, TRANSFERENCIA CBU</p>
              </div>

              <div>
                <label className="block text-xs font-semibold text-main mb-1.5">
                  Pegar Extracto Bancario / Transferencias:
                </label>
                <textarea
                  rows={6}
                  value={pasteText}
                  onChange={(e) => setPasteText(e.target.value)}
                  placeholder={`2026-08-23, $25.000, DNI 38123456, GOMEZ CARLOS, TRANSF BANCARIA\n2026-08-23, $18.500, DNI 40987654, LOPEZ MARIA, PAGO MERCADO PAGO`}
                  className="w-full rounded-xl border border-border bg-surfaceHighlight/50 px-4 py-3 text-xs font-mono text-main placeholder:text-muted/60 focus:outline-none focus:ring-2 focus:ring-primary-500/40"
                />
              </div>

              <div className="flex justify-end gap-3 pt-2">
                <button
                  type="button"
                  onClick={handleParseText}
                  className="flex items-center gap-2 px-5 py-2.5 rounded-xl bg-gradient-to-r from-primary-600 to-emerald-600 hover:from-primary-500 hover:to-emerald-500 text-white text-xs font-bold shadow-lg shadow-primary-500/20 transition-all"
                >
                  <Sparkles className="w-4 h-4" />
                  Procesar y Cruzar con Cartera
                </button>
              </div>
            </div>
          ) : (
            <div className="space-y-4">
              {/* Summary Bar */}
              <div className="grid grid-cols-3 gap-3">
                <div className="p-3 rounded-xl bg-surfaceHighlight border border-border flex items-center justify-between">
                  <div>
                    <p className="text-[11px] text-muted font-medium">Filas Procesadas</p>
                    <p className="text-lg font-bold text-main">{records.length}</p>
                  </div>
                  <FileSpreadsheet className="w-5 h-5 text-muted" />
                </div>
                <div className="p-3 rounded-xl bg-emerald-500/10 border border-emerald-500/30 flex items-center justify-between">
                  <div>
                    <p className="text-[11px] text-emerald-400 font-medium">Coincidencias Exactas</p>
                    <p className="text-lg font-bold text-emerald-400">{totalExactas}</p>
                  </div>
                  <CheckCircle2 className="w-5 h-5 text-emerald-400" />
                </div>
                <div className="p-3 rounded-xl bg-primary-500/10 border border-primary-500/30 flex items-center justify-between">
                  <div>
                    <p className="text-[11px] text-primary-400 font-medium">Monto a Conciliar</p>
                    <p className="text-lg font-bold text-primary-400">{formatCurrency(totalMontoSeleccionado)}</p>
                  </div>
                  <DollarSign className="w-5 h-5 text-primary-400" />
                </div>
              </div>

              {/* Action Toolbar */}
              <div className="flex items-center justify-between pt-1">
                <div className="flex items-center gap-2">
                  <button
                    onClick={() => handleSelectAll(true)}
                    className="text-xs font-semibold text-primary-400 hover:underline flex items-center gap-1"
                  >
                    <CheckCheck className="w-3.5 h-3.5" />
                    Seleccionar Todas las Coincidentes
                  </button>
                  <span className="text-muted text-xs">|</span>
                  <button
                    onClick={() => setRecords([])}
                    className="text-xs font-semibold text-muted hover:text-main flex items-center gap-1"
                  >
                    <RefreshCw className="w-3.5 h-3.5" />
                    Pegar Otro Extracto
                  </button>
                </div>
              </div>

              {/* Table */}
              <div className="border border-border rounded-xl overflow-hidden">
                <table className="w-full text-left text-xs border-collapse">
                  <thead>
                    <tr className="bg-surfaceHighlight/60 border-b border-border text-muted font-semibold uppercase text-[10px]">
                      <th className="py-2.5 px-3 text-center w-10">Sel.</th>
                      <th className="py-2.5 px-3">Fecha</th>
                      <th className="py-2.5 px-3">Cliente / Préstamo Asignado</th>
                      <th className="py-2.5 px-3 text-right">Monto</th>
                      <th className="py-2.5 px-3">Estado Cruce</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border">
                    {records.map((rec) => (
                      <tr 
                        key={rec.id} 
                        className={`hover:bg-surfaceHighlight/30 transition-colors ${rec.seleccionado ? 'bg-primary-500/5' : ''}`}
                      >
                        <td className="py-2.5 px-3 text-center">
                          <input
                            type="checkbox"
                            checked={rec.seleccionado}
                            disabled={!rec.prestamoId}
                            onChange={() => handleToggleSelect(rec.id)}
                            className="rounded border-border text-primary-600 focus:ring-primary-500 h-4 w-4"
                          />
                        </td>
                        <td className="py-2.5 px-3 text-muted font-mono text-[11px]">{rec.fecha}</td>
                        <td className="py-2.5 px-3">
                          {rec.nombreDetectado ? (
                            <div>
                              <p className="font-semibold text-main">{rec.nombreDetectado}</p>
                              <p className="text-[10px] text-muted">DNI {rec.dniDetectado} &bull; Préstamo #{rec.prestamoId}</p>
                            </div>
                          ) : (
                            <p className="text-muted italic text-[11px] truncate max-w-xs">{rec.referencia}</p>
                          )}
                        </td>
                        <td className="py-2.5 px-3 text-right font-bold text-main font-mono">
                          {formatCurrency(rec.monto)}
                        </td>
                        <td className="py-2.5 px-3">
                          {rec.coincidencia === 'exacta' ? (
                            <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-[10px] font-bold bg-emerald-500/10 text-emerald-400 border border-emerald-500/30">
                              <CheckCircle2 className="w-3 h-3" /> Exacta
                            </span>
                          ) : rec.coincidencia === 'parcial' ? (
                            <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-[10px] font-bold bg-amber-500/10 text-amber-400 border border-amber-500/30">
                              <AlertTriangle className="w-3 h-3" /> Parcial
                            </span>
                          ) : (
                            <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-[10px] font-medium bg-surfaceHighlight text-muted border border-border">
                              <HelpCircle className="w-3 h-3" /> Sin coincidencia
                            </span>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>

        {/* Footer */}
        <div className="flex items-center justify-between px-6 py-4 border-t border-border bg-surfaceHighlight/40">
          <button
            type="button"
            onClick={onClose}
            className="px-4 py-2 rounded-xl text-xs font-semibold text-muted hover:text-main hover:bg-surfaceHighlight transition-colors"
          >
            Cerrar
          </button>

          {records.length > 0 && (
            <button
              type="button"
              disabled={isProcessing || totalMontoSeleccionado === 0}
              onClick={handleReconcileBatch}
              className="flex items-center gap-2 px-6 py-2.5 rounded-xl bg-gradient-to-r from-emerald-600 to-teal-600 hover:from-emerald-500 hover:to-teal-500 disabled:opacity-50 text-white text-xs font-bold shadow-lg shadow-emerald-500/20 transition-all"
            >
              {isProcessing ? (
                <>
                  <RefreshCw className="w-4 h-4 animate-spin" />
                  Registrando Pagos en Lote...
                </>
              ) : (
                <>
                  <CheckCheck className="w-4 h-4" />
                  Registrar {records.filter(r => r.seleccionado).length} Pagos Seleccionados
                </>
              )}
            </button>
          )}
        </div>

      </div>
    </div>
  );
}
