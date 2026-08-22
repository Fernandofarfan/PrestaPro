import React, { useState } from 'react';
import { X, Calculator, ArrowRight, DollarSign, Calendar, Percent, RefreshCw } from 'lucide-react';
import { simulateLoan } from '../../services/loanService';
import { SimulacionPrestamoOutputDTO } from '../../types';
import { formatCurrency } from '../../utils/formatters';

interface QuickCalculatorDrawerProps {
  isOpen: boolean;
  onClose: () => void;
}

export const QuickCalculatorDrawer: React.FC<QuickCalculatorDrawerProps> = ({ isOpen, onClose }) => {
  const [monto, setMonto] = useState<number>(100000);
  const [cuotas, setCuotas] = useState<number>(6);
  const [tasa, setTasa] = useState<number>(15);
  const [sistema, setSistema] = useState<number>(1); // 1: Francés, 2: Alemán, 3: Americano, 4: Directo
  const [frecuencia, setFrecuencia] = useState<number>(1); // 1: Mensual, 2: Quincenal, 3: Semanal, 4: Diario
  const [moneda, setMoneda] = useState<string>('ARS');
  const [simulation, setSimulation] = useState<SimulacionPrestamoOutputDTO | null>(null);
  const [loading, setLoading] = useState<boolean>(false);

  const handleSimulate = async (e?: React.FormEvent) => {
    if (e) e.preventDefault();
    setLoading(true);
    try {
      const res = await simulateLoan({
        montoPrestamo: Number(monto),
        cantidadCuotas: Number(cuotas),
        interesMensual: Number(tasa),
        idSistAmortizacion: Number(sistema),
        frecuenciaPago: Number(frecuencia),
        moneda: moneda,
        fechaInicio: new Date().toISOString().split('T')[0]
      });
      setSimulation(res);
    } catch (err) {
      console.error('Error simulating loan:', err);
    } finally {
      setLoading(false);
    }
  };

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 z-50 overflow-hidden">
      <div 
        className="absolute inset-0 bg-black/60 backdrop-blur-sm transition-opacity animate-fade-in"
        onClick={onClose}
      />

      <div className="fixed inset-y-0 right-0 max-w-full flex pl-10">
        <div className="w-screen max-w-md bg-surface border-l border-border shadow-2xl flex flex-col transform transition-transform duration-300 ease-in-out">
          
          {/* Header */}
          <div className="p-4 border-b border-border bg-surfaceHighlight/50 flex items-center justify-between">
            <div className="flex items-center space-x-2.5">
              <div className="p-2 rounded-xl bg-primary-500/20 text-primary-400">
                <Calculator className="w-5 h-5" />
              </div>
              <div>
                <h2 className="text-base font-bold text-main">Simulador Express</h2>
                <p className="text-xs text-muted">Cálculo rápido de cuotas y amortización</p>
              </div>
            </div>
            <button
              onClick={onClose}
              className="p-1.5 text-muted hover:text-main rounded-lg hover:bg-surfaceHighlight transition-colors"
            >
              <X className="w-5 h-5" />
            </button>
          </div>

          {/* Form and Body */}
          <div className="flex-1 overflow-y-auto p-4 space-y-4">
            <form onSubmit={handleSimulate} className="space-y-3.5">
              {/* Monto & Moneda */}
              <div>
                <label className="block text-xs font-semibold text-muted uppercase tracking-wider mb-1">
                  Monto a Prestar
                </label>
                <div className="relative">
                  <span className="absolute inset-y-0 left-0 pl-3 flex items-center text-muted font-bold text-sm">
                    {moneda === 'USD' ? 'US$' : '$'}
                  </span>
                  <input
                    type="number"
                    value={monto}
                    onChange={e => setMonto(Number(e.target.value))}
                    min="100"
                    step="500"
                    className="w-full pl-8 pr-20 py-2 bg-surfaceHighlight/50 border border-border rounded-xl text-main font-semibold focus:outline-none focus:border-primary-500 text-sm"
                    required
                  />
                  <select
                    value={moneda}
                    onChange={e => setMoneda(e.target.value)}
                    className="absolute inset-y-1 right-1 px-2.5 bg-surface border border-border rounded-lg text-xs font-bold text-main focus:outline-none"
                  >
                    <option value="ARS">ARS</option>
                    <option value="USD">USD</option>
                  </select>
                </div>
              </div>

              {/* Cuotas & Tasa */}
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase tracking-wider mb-1">
                    Cantidad Cuotas
                  </label>
                  <input
                    type="number"
                    value={cuotas}
                    onChange={e => setCuotas(Number(e.target.value))}
                    min="1"
                    max="120"
                    className="w-full px-3 py-2 bg-surfaceHighlight/50 border border-border rounded-xl text-main font-semibold focus:outline-none focus:border-primary-500 text-sm"
                    required
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase tracking-wider mb-1">
                    Tasa Interés (%)
                  </label>
                  <div className="relative">
                    <input
                      type="number"
                      value={tasa}
                      onChange={e => setTasa(Number(e.target.value))}
                      min="0"
                      step="0.5"
                      className="w-full px-3 pr-7 py-2 bg-surfaceHighlight/50 border border-border rounded-xl text-main font-semibold focus:outline-none focus:border-primary-500 text-sm"
                      required
                    />
                    <Percent className="w-3.5 h-3.5 absolute right-2.5 top-3 text-muted" />
                  </div>
                </div>
              </div>

              {/* Sistema Amortización & Frecuencia */}
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase tracking-wider mb-1">
                    Sistema
                  </label>
                  <select
                    value={sistema}
                    onChange={e => setSistema(Number(e.target.value))}
                    className="w-full px-2.5 py-2 bg-surfaceHighlight/50 border border-border rounded-xl text-main text-xs font-medium focus:outline-none focus:border-primary-500"
                  >
                    <option value={1}>Francés (Cuota Fija)</option>
                    <option value={2}>Alemán (Cap. Fijo)</option>
                    <option value={3}>Americano (Al final)</option>
                    <option value={4}>Directo (Plano)</option>
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase tracking-wider mb-1">
                    Frecuencia
                  </label>
                  <select
                    value={frecuencia}
                    onChange={e => setFrecuencia(Number(e.target.value))}
                    className="w-full px-2.5 py-2 bg-surfaceHighlight/50 border border-border rounded-xl text-main text-xs font-medium focus:outline-none focus:border-primary-500"
                  >
                    <option value={1}>Mensual</option>
                    <option value={2}>Quincenal</option>
                    <option value={3}>Semanal</option>
                    <option value={4}>Diario</option>
                  </select>
                </div>
              </div>

              <button
                type="submit"
                disabled={loading}
                className="w-full py-2.5 px-4 bg-primary-600 hover:bg-primary-500 text-white font-semibold text-sm rounded-xl transition-all shadow-lg shadow-primary-500/20 flex items-center justify-center space-x-2"
              >
                {loading ? <RefreshCw className="w-4 h-4 animate-spin" /> : <Calculator className="w-4 h-4" />}
                <span>{loading ? 'Calculando...' : 'Calcular Simulación'}</span>
              </button>
            </form>

            {/* Results Section */}
            {simulation && (
              <div className="mt-4 pt-4 border-t border-border space-y-3">
                <div className="p-3.5 bg-primary-500/10 border border-primary-500/20 rounded-xl space-y-2">
                  <div className="flex justify-between items-baseline">
                    <span className="text-xs text-muted uppercase font-bold">Valor Cuota Promedio</span>
                    <span className="text-lg font-extrabold text-primary-400">
                      {formatCurrency(simulation.montoCuota, moneda)}
                    </span>
                  </div>
                  <div className="flex justify-between items-baseline">
                    <span className="text-xs text-muted uppercase font-bold">Total a Devolver</span>
                    <span className="text-sm font-bold text-main">
                      {formatCurrency(simulation.totalAPagar, moneda)}
                    </span>
                  </div>
                  <div className="flex justify-between items-baseline">
                    <span className="text-xs text-muted uppercase font-bold">Interés Total Ganado</span>
                    <span className="text-sm font-bold text-secondary-400">
                      {formatCurrency(simulation.totalAPagar - monto, moneda)}
                    </span>
                  </div>
                </div>

                {/* Table of Installments */}
                <div>
                  <h4 className="text-xs font-bold text-muted uppercase tracking-wider mb-2">Cronograma de Cuotas</h4>
                  <div className="max-h-48 overflow-y-auto border border-border rounded-xl divide-y divide-border text-xs">
                    {simulation.detalleCuotas?.map(c => (
                      <div key={c.numeroCuota} className="flex justify-between items-center px-3 py-2 bg-surface hover:bg-surfaceHighlight">
                        <span className="font-semibold text-main">Cuota #{c.numeroCuota}</span>
                        <div className="text-right">
                          <div className="font-bold text-primary-400">{formatCurrency(c.monto, moneda)}</div>
                          <div className="text-[10px] text-muted">Cap: {formatCurrency(c.capital, moneda)} | Int: {formatCurrency(c.interes, moneda)}</div>
                        </div>
                      </div>
                    ))}
                  </div>
                </div>
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};
