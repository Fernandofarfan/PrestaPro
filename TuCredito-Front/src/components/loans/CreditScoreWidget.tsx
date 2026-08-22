import React from 'react';
import { useQuery } from '@tanstack/react-query';
import { ShieldCheck, AlertTriangle, AlertCircle, CheckCircle2, TrendingUp, DollarSign, Award, Info } from 'lucide-react';
import { getBorrowerScoring } from '../../services/borrowerService';
import { CreditScoringDTO } from '../../types';
import { formatCurrency } from '../../utils/formatters';

interface CreditScoreWidgetProps {
  dni: number;
  cuotaEstimada?: number;
  ingresoDeclarado?: number;
  montoSolicitado?: number;
}

export const CreditScoreWidget: React.FC<CreditScoreWidgetProps> = ({
  dni,
  cuotaEstimada,
  ingresoDeclarado,
  montoSolicitado
}) => {
  const { data: scoreData, isLoading, error } = useQuery<CreditScoringDTO>({
    queryKey: ['credit-scoring', dni],
    queryFn: () => getBorrowerScoring(dni),
    enabled: !!dni && dni > 0,
    staleTime: 1000 * 60 * 10, // 10 mins
  });

  if (isLoading) {
    return (
      <div className="p-5 rounded-2xl bg-surface border border-border animate-pulse flex items-center space-x-4">
        <div className="w-12 h-12 rounded-full bg-surfaceHighlight"></div>
        <div className="flex-1 space-y-2">
          <div className="h-4 bg-surfaceHighlight rounded w-1/3"></div>
          <div className="h-3 bg-surfaceHighlight rounded w-2/3"></div>
        </div>
      </div>
    );
  }

  if (error || !scoreData) {
    return null;
  }

  // DTI Calculation
  const dti = ingresoDeclarado && ingresoDeclarado > 0 && cuotaEstimada && cuotaEstimada > 0
    ? Math.round((cuotaEstimada / ingresoDeclarado) * 100)
    : null;

  const getScoreColor = (score: number) => {
    if (score >= 750) return 'text-emerald-500 bg-emerald-500/10 border-emerald-500/30';
    if (score >= 600) return 'text-blue-500 bg-blue-500/10 border-blue-500/30';
    if (score >= 450) return 'text-amber-500 bg-amber-500/10 border-amber-500/30';
    return 'text-rose-500 bg-rose-500/10 border-rose-500/30';
  };

  const getDtiColor = (ratio: number) => {
    if (ratio <= 30) return { text: 'text-emerald-400', bg: 'bg-emerald-500', label: 'Saludable (≤30%)' };
    if (ratio <= 40) return { text: 'text-amber-400', bg: 'bg-amber-500', label: 'Al Límite (31-40%)' };
    return { text: 'text-rose-400', bg: 'bg-rose-500', label: 'Comprometido (>40%)' };
  };

  const dtiInfo = dti !== null ? getDtiColor(dti) : null;

  return (
    <div className="p-5 rounded-2xl bg-surface border border-border shadow-sm space-y-4">
      {/* Header with Score Badge */}
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-border/70 pb-4">
        <div className="flex items-center space-x-3">
          <div className={`flex flex-col items-center justify-center w-14 h-14 rounded-2xl border-2 font-bold shadow-xs ${getScoreColor(scoreData.score)}`}>
            <span className="text-lg leading-none">{scoreData.score}</span>
            <span className="text-[10px] tracking-wider opacity-80 uppercase">{scoreData.categoria}</span>
          </div>
          <div>
            <div className="flex items-center space-x-2">
              <h4 className="text-sm font-bold text-main">Scoring Paramétrico</h4>
              <span className={`text-[11px] px-2 py-0.5 rounded-full font-medium ${
                scoreData.nivelRiesgo === 'Mínimo' || scoreData.nivelRiesgo === 'Bajo'
                  ? 'bg-emerald-500/15 text-emerald-400 border border-emerald-500/30'
                  : scoreData.nivelRiesgo === 'Moderado'
                  ? 'bg-blue-500/15 text-blue-400 border border-blue-500/30'
                  : 'bg-rose-500/15 text-rose-400 border border-rose-500/30'
              }`}>
                Riesgo {scoreData.nivelRiesgo}
              </span>
            </div>
            <p className="text-xs text-muted">
              Puntualidad histórica: <strong className="text-main">{scoreData.porcentajePuntualidad}%</strong> • Créditos finalizados: <strong className="text-main">{scoreData.prestamosCanceladosExitosamente}</strong>
            </p>
          </div>
        </div>

        {scoreData.montoMaximoSugerido > 0 && (
          <div className="text-right">
            <span className="text-[11px] text-muted uppercase tracking-wider block">Límite Sugerido</span>
            <span className="text-sm font-bold text-primary-400">{formatCurrency(scoreData.montoMaximoSugerido)}</span>
          </div>
        )}
      </div>

      {/* DTI (Relación Cuota / Ingreso) Section */}
      {dti !== null && dtiInfo && (
        <div className="p-3.5 rounded-xl bg-surfaceHighlight/40 border border-border/70 space-y-2">
          <div className="flex items-center justify-between text-xs">
            <div className="flex items-center space-x-1.5 font-medium text-main">
              <TrendingUp className="w-3.5 h-3.5 text-primary-400" />
              <span>Capacidad de Pago (Ratio Cuota / Ingreso DTI):</span>
            </div>
            <span className={`font-bold ${dtiInfo.text}`}>
              {dti}% - {dtiInfo.label}
            </span>
          </div>
          <div className="w-full h-2 rounded-full bg-surfaceHighlight overflow-hidden">
            <div
              className={`h-full rounded-full transition-all duration-500 ${dtiInfo.bg}`}
              style={{ width: `${Math.min(100, dti)}%` }}
            ></div>
          </div>
          {dti > 35 && (
            <p className="text-[11px] text-amber-400 flex items-center space-x-1 pt-0.5">
              <AlertTriangle className="w-3 h-3 shrink-0" />
              <span>Advertencia: La cuota supera el umbral prudencial del 35% del ingreso mensual. Se sugiere requerir garante o extender plazo.</span>
            </p>
          )}
        </div>
      )}

      {/* Positive & Negative Factors Grid */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-3 text-xs">
        {/* Positivos */}
        {scoreData.factoresPositivos && scoreData.factoresPositivos.length > 0 && (
          <div className="space-y-1.5 p-3 rounded-xl bg-emerald-500/5 border border-emerald-500/15">
            <span className="font-semibold text-emerald-400 flex items-center space-x-1">
              <CheckCircle2 className="w-3.5 h-3.5" />
              <span>Factores Favorables</span>
            </span>
            <ul className="space-y-1 text-slate-300">
              {scoreData.factoresPositivos.map((f, i) => (
                <li key={i} className="flex items-start space-x-1.5">
                  <span className="text-emerald-500 font-bold">•</span>
                  <span>{f}</span>
                </li>
              ))}
            </ul>
          </div>
        )}

        {/* Negativos o Alertas */}
        {scoreData.factoresNegativos && scoreData.factoresNegativos.length > 0 && (
          <div className="space-y-1.5 p-3 rounded-xl bg-rose-500/5 border border-rose-500/15">
            <span className="font-semibold text-rose-400 flex items-center space-x-1">
              <AlertCircle className="w-3.5 h-3.5" />
              <span>Puntos de Atención / Riesgo</span>
            </span>
            <ul className="space-y-1 text-slate-300">
              {scoreData.factoresNegativos.map((f, i) => (
                <li key={i} className="flex items-start space-x-1.5">
                  <span className="text-rose-500 font-bold">•</span>
                  <span>{f}</span>
                </li>
              ))}
            </ul>
          </div>
        )}
      </div>

      {/* Decision Engine Recommendation */}
      {scoreData.recomendacion && (
        <div className="flex items-start space-x-2.5 p-3 rounded-xl bg-primary-500/10 border border-primary-500/20 text-xs text-primary-300">
          <Info className="w-4 h-4 text-primary-400 shrink-0 mt-0.5" />
          <div>
            <strong className="text-primary-200">Dictamen del Motor de Decisión: </strong>
            <span>{scoreData.recomendacion}</span>
          </div>
        </div>
      )}
    </div>
  );
};
