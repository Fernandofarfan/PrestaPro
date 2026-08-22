import React, { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import {
  ResponsiveContainer,
  BarChart,
  Bar,
  XAxis,
  YAxis,
  Tooltip,
  Legend,
  CartesianGrid,
  Line,
  ComposedChart,
  Area
} from 'recharts';
import { TrendingUp, DollarSign, Calendar, ShieldCheck, ArrowUpRight, ArrowDownRight, Layers } from 'lucide-react';
import { getCashflowForecast } from '../../services/analyticsService';
import { CashflowForecastDTO } from '../../types';
import { formatCurrency } from '../../utils/formatters';

export const CashflowForecastChart: React.FC<{ onOpenVintageModal?: () => void }> = ({
  onOpenVintageModal
}) => {
  const [horizonte, setHorizonte] = useState<'30' | '60' | '90' | '180'>('90');

  const { data: forecast, isLoading, error } = useQuery<CashflowForecastDTO>({
    queryKey: ['cashflow-forecast'],
    queryFn: getCashflowForecast,
    staleTime: 1000 * 60 * 5, // 5 mins
  });

  if (isLoading) {
    return (
      <div className="p-6 rounded-2xl bg-surface border border-border shadow-sm animate-pulse space-y-4">
        <div className="h-5 bg-surfaceHighlight rounded w-1/4"></div>
        <div className="h-64 bg-surfaceHighlight rounded-xl"></div>
      </div>
    );
  }

  if (error || !forecast) {
    return null;
  }

  const chartData = forecast.periodos.map(p => ({
    name: p.periodo,
    Esperado: p.cobranzaEsperada,
    Ponderado: p.cobranzaPonderadaRiesgo,
    Egresos: p.egresosEstimados,
    Neto: p.flujoNetoProyectado,
    Cuotas: p.cantidadCuotasAVencer
  }));

  const currentTotal =
    horizonte === '30' ? forecast.totalCobranzasProyectadas30Dias :
    horizonte === '60' ? forecast.totalCobranzasProyectadas60Dias :
    horizonte === '90' ? forecast.totalCobranzasProyectadas90Dias :
    forecast.totalCobranzasProyectadas180Dias;

  return (
    <div className="p-6 rounded-2xl bg-surface border border-border shadow-sm space-y-6">
      {/* Header */}
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <div className="flex items-center space-x-2">
            <div className="p-2 rounded-xl bg-primary-500/10 text-primary-400">
              <TrendingUp className="w-5 h-5" />
            </div>
            <div>
              <h3 className="text-base font-bold text-main">Proyección de Flujo de Fondos (Cashflow Forecast)</h3>
              <p className="text-xs text-muted">Ingresos proyectados por cobranzas y liquidez estimada</p>
            </div>
          </div>
        </div>

        {/* Actions & Filters */}
        <div className="flex items-center space-x-2">
          {onOpenVintageModal && (
            <button
              onClick={onOpenVintageModal}
              className="flex items-center space-x-1.5 px-3 py-1.5 rounded-xl bg-surfaceHighlight hover:bg-surfaceHighlight/80 border border-border text-xs font-semibold text-main transition-colors"
            >
              <Layers className="w-3.5 h-3.5 text-primary-400" />
              <span>Matriz de Cosechas (Vintage)</span>
            </button>
          )}

          <div className="flex items-center bg-surfaceHighlight/60 p-1 rounded-xl border border-border text-xs">
            {(['30', '60', '90', '180'] as const).map(d => (
              <button
                key={d}
                onClick={() => setHorizonte(d)}
                className={`px-3 py-1 rounded-lg font-medium transition-all ${
                  horizonte === d
                    ? 'bg-primary-600 text-white shadow-xs'
                    : 'text-muted hover:text-main'
                }`}
              >
                {d}d
              </button>
            ))}
          </div>
        </div>
      </div>

      {/* KPI Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
        <div className="p-3.5 rounded-xl bg-surfaceHighlight/30 border border-border/70">
          <span className="text-[11px] text-muted uppercase font-medium">Cobranza Proyectada ({horizonte} días)</span>
          <div className="text-lg font-bold text-main mt-0.5">{formatCurrency(currentTotal)}</div>
          <span className="text-[10px] text-emerald-400 flex items-center mt-1">
            <ArrowUpRight className="w-3 h-3 mr-0.5" /> Ingresos contractualmente pactados
          </span>
        </div>

        <div className="p-3.5 rounded-xl bg-surfaceHighlight/30 border border-border/70">
          <span className="text-[11px] text-muted uppercase font-medium">Ingreso Ponderado por Riesgo</span>
          <div className="text-lg font-bold text-primary-400 mt-0.5">
            {formatCurrency(Math.round(currentTotal * 0.92))}
          </div>
          <span className="text-[10px] text-muted flex items-center mt-1">
            <ShieldCheck className="w-3 h-3 mr-0.5 text-primary-400" /> Factor de cumplimiento estimado ~92%
          </span>
        </div>

        <div className="p-3.5 rounded-xl bg-surfaceHighlight/30 border border-border/70">
          <span className="text-[11px] text-muted uppercase font-medium">Saldo Líquido en Caja / Bancos</span>
          <div className="text-lg font-bold text-emerald-400 mt-0.5">
            {formatCurrency(forecast.saldoCajaDisponibleActual)}
          </div>
          <span className="text-[10px] text-muted flex items-center mt-1">
            <DollarSign className="w-3 h-3 mr-0.5 text-emerald-400" /> Disponible inmediato para colocación
          </span>
        </div>

        <div className="p-3.5 rounded-xl bg-surfaceHighlight/30 border border-border/70">
          <span className="text-[11px] text-muted uppercase font-medium">Flujo Neto Total Estimado</span>
          <div className="text-lg font-bold text-secondary-400 mt-0.5">
            {formatCurrency(Math.round(forecast.saldoCajaDisponibleActual + (currentTotal * 0.75)))}
          </div>
          <span className="text-[10px] text-muted flex items-center mt-1">
            Caja actual + cobranzas netas
          </span>
        </div>
      </div>

      {/* Chart */}
      <div className="h-72 w-full pt-2">
        <ResponsiveContainer width="100%" height="100%">
          <ComposedChart data={chartData} margin={{ top: 10, right: 10, left: -20, bottom: 0 }}>
            <CartesianGrid strokeDasharray="3 3" stroke="#334155" opacity={0.3} />
            <XAxis dataKey="name" stroke="#94a3b8" fontSize={11} tickLine={false} />
            <YAxis stroke="#94a3b8" fontSize={11} tickFormatter={v => `$${(v / 1000).toFixed(0)}k`} />
            <Tooltip
              contentStyle={{
                backgroundColor: '#0f172a',
                borderColor: '#334155',
                borderRadius: '12px',
                fontSize: '12px',
                color: '#fff',
                boxShadow: '0 10px 25px -5px rgba(0, 0, 0, 0.5)'
              }}
              formatter={(val: any) => [`$${Number(val).toLocaleString()}`, '']}
            />
            <Legend wrapperStyle={{ fontSize: '11px', paddingTop: '10px' }} />
            <Bar dataKey="Esperado" name="Cobranza Pactada" fill="#6366f1" radius={[6, 6, 0, 0]} barSize={24} />
            <Bar dataKey="Ponderado" name="Cobranza Ponderada (Riesgo)" fill="#10b981" radius={[6, 6, 0, 0]} barSize={24} />
            <Line type="monotone" dataKey="Neto" name="Flujo Neto Proyectado" stroke="#f59e0b" strokeWidth={3} dot={{ r: 4 }} />
          </ComposedChart>
        </ResponsiveContainer>
      </div>
    </div>
  );
};
