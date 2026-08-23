import React from 'react';
import { useQuery } from '@tanstack/react-query';
import { X, Layers, TrendingUp, AlertTriangle, CheckCircle, Percent, PieChart, ShieldAlert } from 'lucide-react';
import { getVintageAnalysis, getPortfolioPerformance } from '../../services/analyticsService';
import { VintageAnalysisDTO, PortfolioPerformanceDTO } from '../../types';
import { formatCurrency } from '../../utils/formatters';

interface VintageAnalysisModalProps {
  isOpen: boolean;
  onClose: () => void;
}

export const VintageAnalysisModal: React.FC<VintageAnalysisModalProps> = ({ isOpen, onClose }) => {
  const { data: vintageData, isLoading: isVintageLoading } = useQuery<VintageAnalysisDTO>({
    queryKey: ['vintage-analysis'],
    queryFn: getVintageAnalysis,
    enabled: isOpen,
  });

  const { data: perfData, isLoading: isPerfLoading } = useQuery<PortfolioPerformanceDTO>({
    queryKey: ['portfolio-performance'],
    queryFn: getPortfolioPerformance,
    enabled: isOpen,
  });

  if (!isOpen) return null;

  const getHeatmapColor = (percent: number) => {
    if (percent === 0) return 'bg-slate-800 text-slate-400';
    if (percent < 5) return 'bg-emerald-500/20 text-emerald-300 font-semibold';
    if (percent < 15) return 'bg-amber-500/25 text-amber-300 font-semibold';
    return 'bg-rose-500/30 text-rose-300 font-bold';
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/75 backdrop-blur-xs animate-in fade-in duration-150">
      <div className="w-full max-w-4xl bg-surface border border-border rounded-2xl shadow-2xl overflow-hidden flex flex-col max-h-[90vh]">
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-border bg-surfaceHighlight/50">
          <div className="flex items-center space-x-3">
            <div className="p-2 rounded-xl bg-primary-500/10 text-primary-400">
              <Layers className="w-5 h-5" />
            </div>
            <div>
              <h3 className="text-base font-bold text-main">Análisis de Cosechas & Rendimiento (Vintage Analysis)</h3>
              <p className="text-xs text-muted">Maduración de mora por cohorte de originación y métricas TIR / PAR</p>
            </div>
          </div>
          <button onClick={onClose} className="p-1.5 rounded-lg text-muted hover:text-main hover:bg-surfaceHighlight">
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Content */}
        <div className="overflow-y-auto p-6 space-y-6">
          {/* Executive Performance KPIs */}
          {perfData && (
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-3">
              <div className="p-3 rounded-xl bg-surfaceHighlight/40 border border-border">
                <span className="text-[10px] text-muted uppercase font-medium block">TIR Ponderada</span>
                <span className="text-base font-bold text-emerald-400">{perfData.tirAnualizadaPonderada}%</span>
                <span className="text-[10px] text-muted block">Anual Efectiva</span>
              </div>

              <div className="p-3 rounded-xl bg-surfaceHighlight/40 border border-border">
                <span className="text-[10px] text-muted uppercase font-medium block">Rendimiento Mensual</span>
                <span className="text-base font-bold text-primary-400">{perfData.rendimientoEfectivoMensual}%</span>
                <span className="text-[10px] text-muted block">Tasa Media</span>
              </div>

              <div className="p-3 rounded-xl bg-surfaceHighlight/40 border border-border">
                <span className="text-[10px] text-muted uppercase font-medium block">PAR 30 (Riesgo &gt;30d)</span>
                <span className="text-base font-bold text-amber-400">{perfData.par30}%</span>
                <span className="text-[10px] text-muted block">Cartera en Mora</span>
              </div>

              <div className="p-3 rounded-xl bg-surfaceHighlight/40 border border-border">
                <span className="text-[10px] text-muted uppercase font-medium block">PAR 60 (Riesgo &gt;60d)</span>
                <span className="text-base font-bold text-amber-500">{perfData.par60}%</span>
                <span className="text-[10px] text-muted block">Atraso Medio</span>
              </div>

              <div className="p-3 rounded-xl bg-surfaceHighlight/40 border border-border">
                <span className="text-[10px] text-muted uppercase font-medium block">NPL (+90d Mora)</span>
                <span className="text-base font-bold text-rose-400">{perfData.nplRatio}%</span>
                <span className="text-[10px] text-muted block">Incobrabilidad</span>
              </div>

              <div className="p-3 rounded-xl bg-surfaceHighlight/40 border border-border">
                <span className="text-[10px] text-muted uppercase font-medium block">Intereses Cobrados</span>
                <span className="text-base font-bold text-secondary-400">{formatCurrency(perfData.interesesTotalesPercibidos)}</span>
                <span className="text-[10px] text-muted block">Ganancia Bruta</span>
              </div>
            </div>
          )}

          {/* Vintage Cohort Matrix Table */}
          <div className="space-y-2">
            <div className="flex items-center justify-between">
              <h4 className="text-xs font-bold uppercase tracking-wider text-main flex items-center space-x-1.5">
                <PieChart className="w-4 h-4 text-primary-400" />
                <span>Matriz de Transición de Mora por Cohorte (Vintage Matrix)</span>
              </h4>
              <div className="flex items-center space-x-2 text-[11px] text-muted">
                <span className="flex items-center"><span className="w-2 h-2 rounded-full bg-emerald-500 mr-1"></span> &lt;5% Saludable</span>
                <span className="flex items-center"><span className="w-2 h-2 rounded-full bg-amber-500 mr-1"></span> 5-15% Alerta</span>
                <span className="flex items-center"><span className="w-2 h-2 rounded-full bg-rose-500 mr-1"></span> &gt;15% Crítico</span>
              </div>
            </div>

            <div className="rounded-xl border border-border overflow-hidden">
              <table className="w-full text-xs text-left">
                <thead className="bg-surfaceHighlight text-muted uppercase font-semibold">
                  <tr>
                    <th className="px-4 py-3">Mes Origen</th>
                    <th className="px-4 py-3">Capital Colocado</th>
                    <th className="px-3 py-3 text-center">Créditos</th>
                    <th className="px-3 py-3 text-center">Mora M1 (30d)</th>
                    <th className="px-3 py-3 text-center">Mora M2 (60d)</th>
                    <th className="px-3 py-3 text-center">Mora M3 (90d)</th>
                    <th className="px-4 py-3 text-center">Recupero %</th>
                    <th className="px-4 py-3 text-right">Estado</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border">
                  {isVintageLoading ? (
                    <tr>
                      <td colSpan={8} className="p-8 text-center text-muted">Cargando datos de cosechas...</td>
                    </tr>
                  ) : !vintageData || vintageData.cosechas.length === 0 ? (
                    <tr>
                      <td colSpan={8} className="p-8 text-center text-muted">No hay suficientes cohortes de datos históricos.</td>
                    </tr>
                  ) : (
                    vintageData.cosechas.map((c, i) => (
                      <tr key={i} className="hover:bg-surfaceHighlight/30 transition-colors">
                        <td className="px-4 py-3 font-semibold text-main">{c.mesOrigen}</td>
                        <td className="px-4 py-3 text-main font-medium">{formatCurrency(c.capitalColocado)}</td>
                        <td className="px-3 py-3 text-center text-muted">{c.cantidadCreditos}</td>
                        <td className="px-3 py-3 text-center">
                          <span className={`px-2 py-1 rounded-md text-xs inline-block ${getHeatmapColor(c.moraM1Percent)}`}>
                            {c.moraM1Percent}%
                          </span>
                        </td>
                        <td className="px-3 py-3 text-center">
                          <span className={`px-2 py-1 rounded-md text-xs inline-block ${getHeatmapColor(c.moraM2Percent)}`}>
                            {c.moraM2Percent}%
                          </span>
                        </td>
                        <td className="px-3 py-3 text-center">
                          <span className={`px-2 py-1 rounded-md text-xs inline-block ${getHeatmapColor(c.moraM3Percent)}`}>
                            {c.moraM3Percent}%
                          </span>
                        </td>
                        <td className="px-4 py-3 text-center">
                          <div className="flex items-center justify-center space-x-2">
                            <span className="font-bold text-main">{c.recuperoPercent}%</span>
                          </div>
                        </td>
                        <td className="px-4 py-3 text-right">
                          <span className={`px-2.5 py-0.5 rounded-full text-[10px] font-semibold ${
                            c.estadoCosecha === 'Cerrada'
                              ? 'bg-emerald-500/15 text-emerald-400 border border-emerald-500/30'
                              : c.estadoCosecha === 'Madura'
                              ? 'bg-blue-500/15 text-blue-400 border border-blue-500/30'
                              : 'bg-amber-500/15 text-amber-400 border border-amber-500/30'
                          }`}>
                            {c.estadoCosecha}
                          </span>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>

        {/* Footer */}
        <div className="flex items-center justify-end px-6 py-4 border-t border-border bg-surfaceHighlight/30">
          <button
            onClick={onClose}
            className="px-5 py-2 rounded-xl bg-primary-600 hover:bg-primary-500 text-white text-xs font-semibold shadow-md shadow-primary-600/20 transition-colors"
          >
            Entendido / Cerrar
          </button>
        </div>
      </div>
    </div>
  );
};
