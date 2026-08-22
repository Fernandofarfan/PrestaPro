import React from 'react';
import { 
  CheckCircle2, 
  Clock, 
  AlertCircle, 
  DollarSign, 
  Calendar, 
  RefreshCw, 
  Award,
  Sparkles
} from 'lucide-react';
import { PrestamoDTO, Cuota, PagoOutputDTO } from '../../types';
import { formatCurrency, formatDate } from '../../utils/formatters';

interface LoanTimelineProps {
  loan: PrestamoDTO;
  installments: Cuota[];
  payments?: PagoOutputDTO[];
}

export const LoanTimeline: React.FC<LoanTimelineProps> = ({ loan, installments, payments }) => {
  // Build chronological timeline events
  const events = [];

  // Event 0: Loan Origination / Disbursement
  events.push({
    id: 'origination',
    title: 'Desembolso y Otorgamiento de Crédito',
    description: `Se otorgaron ${formatCurrency(loan.montoOtorgado, loan.moneda)} en ${loan.cantidadCtas} cuotas a una tasa del ${loan.tasaInteres}%.`,
    date: loan.fechaOtorgamiento,
    type: 'success',
    icon: Sparkles,
    badge: 'Desembolsado'
  });

  // Events: Installment milestones (grouped or payments)
  const sortedInstallments = [...installments].sort((a, b) => a.nroCuota - b.nroCuota);

  sortedInstallments.forEach(inst => {
    const isPaid = inst.idEstado === 2; // Pagada
    const isOverdue = inst.idEstado === 3 || (!isPaid && new Date(inst.fecVto) < new Date()); // Vencida
    const isPartial = inst.idEstado === 4;

    if (isPaid) {
      events.push({
        id: `inst-${inst.idCuota}`,
        title: `Cuota #${inst.nroCuota} Pagada`,
        description: `Cancelación completa de cuota por ${formatCurrency(inst.monto, loan.moneda)}.`,
        date: inst.fecVto,
        type: 'paid',
        icon: CheckCircle2,
        badge: 'Pagado'
      });
    } else if (isOverdue) {
      events.push({
        id: `inst-${inst.idCuota}`,
        title: `Cuota #${inst.nroCuota} Vencida / En Mora`,
        description: `Vencimiento no registrado el ${formatDate(inst.fecVto)}. Saldo pendiente: ${formatCurrency(inst.saldoPendiente || inst.monto, loan.moneda)}.`,
        date: inst.fecVto,
        type: 'danger',
        icon: AlertCircle,
        badge: 'En Mora'
      });
    } else {
      events.push({
        id: `inst-${inst.idCuota}`,
        title: `Cuota #${inst.nroCuota} Programada`,
        description: `Vence el ${formatDate(inst.fecVto)} por ${formatCurrency(inst.monto, loan.moneda)}.`,
        date: inst.fecVto,
        type: 'pending',
        icon: Clock,
        badge: 'Pendiente'
      });
    }
  });

  // Final status event
  if (loan.idEstado === 2) {
    events.push({
      id: 'completed',
      title: 'Préstamo Completado & Cancelado',
      description: 'El crédito se encuentra 100% saldado. Cliente elegible para ampliación de línea.',
      date: new Date().toISOString(),
      type: 'completed',
      icon: Award,
      badge: 'Finalizado'
    });
  } else if (loan.idEstado === 5) {
    events.push({
      id: 'refinanced',
      title: 'Préstamo Refinanciado',
      description: 'El saldo y punitorios fueron consolidados en un nuevo crédito reestructurado.',
      date: new Date().toISOString(),
      type: 'refinanced',
      icon: RefreshCw,
      badge: 'Refinanciado'
    });
  }

  return (
    <div className="bg-surface border border-border rounded-2xl p-6">
      <div className="flex items-center justify-between mb-6 pb-3 border-b border-border">
        <div>
          <h3 className="text-base font-bold text-main">Línea de Tiempo & Trazabilidad</h3>
          <p className="text-xs text-muted">Historial de desembolsos, cobranzas y vencimientos</p>
        </div>
        <span className="text-xs font-semibold px-2.5 py-1 bg-primary-500/10 text-primary-400 border border-primary-500/20 rounded-lg">
          {events.length} Hitos Registrados
        </span>
      </div>

      <div className="relative pl-6 space-y-6 before:absolute before:left-2.5 before:top-3 before:bottom-3 before:w-0.5 before:bg-border">
        {events.map((ev, index) => {
          const Icon = ev.icon;
          let colorStyle = 'bg-surfaceHighlight text-muted border-border';
          let badgeStyle = 'bg-surfaceHighlight text-muted';

          if (ev.type === 'success' || ev.type === 'completed') {
            colorStyle = 'bg-secondary-500/20 text-secondary-400 border-secondary-500/40 ring-4 ring-secondary-500/10';
            badgeStyle = 'bg-secondary-500/15 text-secondary-400 border border-secondary-500/30';
          } else if (ev.type === 'paid') {
            colorStyle = 'bg-emerald-500/20 text-emerald-400 border-emerald-500/40';
            badgeStyle = 'bg-emerald-500/15 text-emerald-400 border border-emerald-500/30';
          } else if (ev.type === 'danger') {
            colorStyle = 'bg-red-500/20 text-red-400 border-red-500/40 ring-4 ring-red-500/10';
            badgeStyle = 'bg-red-500/15 text-red-400 border border-red-500/30';
          } else if (ev.type === 'refinanced') {
            colorStyle = 'bg-purple-500/20 text-purple-400 border-purple-500/40';
            badgeStyle = 'bg-purple-500/15 text-purple-400 border border-purple-500/30';
          }

          return (
            <div key={ev.id} className="relative flex items-start group">
              {/* Timeline dot */}
              <div className={`absolute -left-6 mt-1 flex items-center justify-center w-6 h-6 rounded-full border bg-surface transition-transform group-hover:scale-110 ${colorStyle}`}>
                <Icon className="w-3 h-3" />
              </div>

              {/* Event Content */}
              <div className="ml-4 flex-1 bg-surfaceHighlight/40 border border-border/60 rounded-xl p-3.5 hover:border-border transition-all">
                <div className="flex items-center justify-between gap-2 mb-1">
                  <span className="text-sm font-bold text-main">{ev.title}</span>
                  <span className={`text-[10px] font-bold uppercase tracking-wider px-2 py-0.5 rounded-full ${badgeStyle}`}>
                    {ev.badge}
                  </span>
                </div>
                <p className="text-xs text-muted leading-relaxed mb-2">{ev.description}</p>
                <div className="flex items-center text-[11px] text-muted space-x-1.5">
                  <Calendar className="w-3 h-3" />
                  <span>{formatDate(ev.date)}</span>
                </div>
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
};
