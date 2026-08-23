import { useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getLoanById, getLoanSummary, deleteLoan, getRefinanciacionPreview, refinanciarLoan, getPayoffPreview, executePayoff } from '../services/loanService';
import { getInstallments } from '../services/installmentService';
import { registrarPagoCascada } from '../services/paymentService';
import { getBorrowerByDni } from '../services/borrowerService';
import { getProfile } from '../services/authService';
import { 
  ArrowLeft, 
  Calendar, 
  PieChart, 
  AlertCircle, 
  Clock, 
  CreditCard, 
  Trash2, 
  Zap, 
  Edit2, 
  Save, 
  X, 
  FileText, 
  FileCheck2, 
  FileSignature, 
  RefreshCcw, 
  MessageCircle,
  Percent,
  CalendarDays,
  DollarSign,
  Printer,
  History,
  ShieldCheck,
  Award,
  QrCode,
  PenTool
} from 'lucide-react';
import { Cuota, RefinanciacionPreviewDTO, RefinanciarPrestamoRequestDTO, PayoffPreviewDTO } from '../types';
import { LoanStatus, InstallmentStatus, getLoanStatusLabel, getInstallmentStatusLabel, getPaymentFrequencyLabel } from '../types/enums';
import { StatusBadge } from '../components/ui/StatusBadge';
import { formatCurrency, formatDate } from '../utils/formatters';
import { exportLoanDetailPDF, exportLoanContractPDF, exportPromissoryNotePDF, exportDebtFreeCertificatePDF, generateWhatsAppPaymentLink } from '../utils/pdfGenerator';
import { printThermalReceipt } from '../utils/thermalPrinter';
import { sendUpcomingDueReminder, sendOverdueNotice } from '../utils/whatsappUtils';
import { LoanTimeline } from '../components/loans/LoanTimeline';
import { PaymentModal } from '../components/payments/PaymentModal';
import { ConfirmationModal } from '../components/ui/ConfirmationModal';
import { DigitalSignatureModal } from '../components/loans/DigitalSignatureModal';
import { CreditScoreWidget } from '../components/loans/CreditScoreWidget';
import { OnlinePaymentModal } from '../components/payments/OnlinePaymentModal';
import { useToast } from '../context/ToastContext';
import { useLoanAliases } from '../hooks/useLoanAliases';

export function LoanDetails() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { addToast } = useToast();
  const queryClient = useQueryClient();
  const { getAlias, setAlias } = useLoanAliases();
  const loanId = parseInt(id || '0');

  const [activeTab, setActiveTab] = useState<'cuotas' | 'timeline'>('cuotas');
  const [selectedInstallment, setSelectedInstallment] = useState<Cuota | null>(null);
  const [isPaymentModalOpen, setIsPaymentModalOpen] = useState(false);
  const [isAdvancePayment, setIsAdvancePayment] = useState(false);
  const [isDeleteModalOpen, setIsDeleteModalOpen] = useState(false);
  const [isRefinanciarOpen, setIsRefinanciarOpen] = useState(false);
  
  // Digital Signature State
  const [isSignatureModalOpen, setIsSignatureModalOpen] = useState(false);
  const [digitalSignatureUrl, setDigitalSignatureUrl] = useState<string | null>(null);

  // Online Payment State
  const [isOnlinePaymentModalOpen, setIsOnlinePaymentModalOpen] = useState(false);
  const [selectedCuotaForOnline, setSelectedCuotaForOnline] = useState<Cuota | null>(null);

  const [isEditingAlias, setIsEditingAlias] = useState(false);
  const [aliasInput, setAliasInput] = useState('');

  // Refinancing Form State
  const [refinanciarForm, setRefinanciarForm] = useState<RefinanciarPrestamoRequestDTO>({
    idPrestamoAnterior: loanId,
    cantidadCuotasNuevas: 12,
    nuevaTasaInteres: 5,
    idSistAmortizacion: 1,
    frecuenciaPago: 1,
    descuentoQuitaMora: 0,
    fecha1erVencimiento: new Date(new Date().setMonth(new Date().getMonth() + 1)).toISOString().split('T')[0]
  });

  const handleSaveAlias = () => {
    if (loanId) {
      setAlias(loanId, aliasInput);
      setIsEditingAlias(false);
      addToast('Alias guardado correctamente', 'success');
    }
  };

  // Queries
  const { data: loan, isLoading: isLoadingLoan } = useQuery({
    queryKey: ['loan', loanId],
    queryFn: () => getLoanById(loanId),
    enabled: !!loanId,
  });

  const { data: borrower } = useQuery({
    queryKey: ['borrower', loan?.dniPrestatario],
    queryFn: () => getBorrowerByDni(loan!.dniPrestatario),
    enabled: !!loan?.dniPrestatario,
  });

  const { data: lender } = useQuery({
    queryKey: ['lenderProfile'],
    queryFn: () => getProfile(),
  });

  const { data: summary, isLoading: isLoadingSummary } = useQuery({
    queryKey: ['loanSummary', loanId],
    queryFn: () => getLoanSummary(loanId),
    enabled: !!loanId,
  });

  const { data: installments, isLoading: isLoadingInstallments } = useQuery({
    queryKey: ['installments', loanId],
    queryFn: () => getInstallments({ idPrestamo: loanId }),
    enabled: !!loanId,
  });

  const { data: refinanciarPreview, isLoading: isLoadingPreview, refetch: refetchPreview } = useQuery({
    queryKey: ['refinanciarPreview', loanId],
    queryFn: () => getRefinanciacionPreview(loanId),
    enabled: isRefinanciarOpen && !!loanId,
  });

  // Mutations
  const deleteMutation = useMutation({
    mutationFn: deleteLoan,
    onSuccess: () => {
      addToast('Préstamo eliminado correctamente', 'success');
      navigate('/loans');
    },
    onError: () => {
      addToast('Error al eliminar el préstamo', 'error');
    }
  });

  const refinanciarMutation = useMutation({
    mutationFn: (dto: RefinanciarPrestamoRequestDTO) => refinanciarLoan(dto),
    onSuccess: (nuevoPrestamo) => {
      addToast('¡Préstamo refinanciado con éxito! Se ha generado una nueva operación consolidada.', 'success');
      setIsRefinanciarOpen(false);
      queryClient.invalidateQueries({ queryKey: ['loans'] });
      queryClient.invalidateQueries({ queryKey: ['loan', loanId] });
      queryClient.invalidateQueries({ queryKey: ['dashboard-kpis'] });
      if (nuevoPrestamo?.idPrestamo) {
        navigate(`/loans/${nuevoPrestamo.idPrestamo}`);
      }
    },
    onError: (err: any) => {
      addToast(err?.response?.data?.message || 'Error al procesar la refinanciación', 'error');
    }
  });

  const [isPayoffModalOpen, setIsPayoffModalOpen] = useState(false);
  const [payoffPaymentMethod, setPayoffPaymentMethod] = useState(1);
  const [payoffDiscountMora, setPayoffDiscountMora] = useState(0);
  const [payoffNotes, setPayoffNotes] = useState('');

  const { data: payoffPreview, isLoading: isLoadingPayoff } = useQuery<PayoffPreviewDTO>({
    queryKey: ['payoffPreview', loanId],
    queryFn: () => getPayoffPreview(loanId),
    enabled: isPayoffModalOpen && !!loanId,
  });

  const payoffMutation = useMutation({
    mutationFn: (data: any) => executePayoff(loanId, data),
    onSuccess: () => {
      addToast('¡Préstamo liquidado y cancelado exitosamente! Se ha emitido el Certificado de Libre Deuda.', 'success');
      setIsPayoffModalOpen(false);
      queryClient.invalidateQueries({ queryKey: ['loans'] });
      queryClient.invalidateQueries({ queryKey: ['loan', loanId] });
      queryClient.invalidateQueries({ queryKey: ['installments', loanId] });
      queryClient.invalidateQueries({ queryKey: ['loanSummary', loanId] });
      queryClient.invalidateQueries({ queryKey: ['cajaResumen'] });

      if (loan) {
        exportDebtFreeCertificatePDF(loan, borrower, lender);
      }
    },
    onError: (err: any) => {
      addToast(err?.response?.data?.message || 'Error al procesar la liquidación anticipada', 'error');
    }
  });

  // Cobro en Cascada State & Mutation
  const [isCascadaModalOpen, setIsCascadaModalOpen] = useState(false);
  const [cascadaMonto, setCascadaMonto] = useState<number>(0);
  const [cascadaMedioPago, setCascadaMedioPago] = useState<number>(1);
  const [cascadaObservaciones, setCascadaObservaciones] = useState<string>('');

  const cascadaMutation = useMutation({
    mutationFn: () => registrarPagoCascada({
      idPrestamo: loanId,
      montoTotal: cascadaMonto,
      idMedioPago: cascadaMedioPago,
      observaciones: cascadaObservaciones
    }),
    onSuccess: (res) => {
      addToast(res.mensaje || '¡Cobro en cascada registrado exitosamente!', 'success');
      setIsCascadaModalOpen(false);
      queryClient.invalidateQueries({ queryKey: ['loans'] });
      queryClient.invalidateQueries({ queryKey: ['loan', loanId] });
      queryClient.invalidateQueries({ queryKey: ['installments', loanId] });
      queryClient.invalidateQueries({ queryKey: ['loanSummary', loanId] });
      queryClient.invalidateQueries({ queryKey: ['resumenCaja'] });
    },
    onError: (err: any) => {
      addToast(err?.response?.data?.message || 'Error al procesar el cobro en cascada', 'error');
    }
  });

  const lastPendingInstallment = installments?.filter(i => i.idEstado === InstallmentStatus.Pending)
    .sort((a, b) => b.nroCuota - a.nroCuota)[0];


  if (isLoadingLoan || isLoadingInstallments || isLoadingSummary) {
    return (
      <div className="space-y-6 max-w-7xl mx-auto animate-pulse py-4">
        <div className="flex flex-col md:flex-row justify-between items-start md:items-center gap-4">
          <div className="h-10 w-64 bg-surfaceHighlight/70 rounded-xl"></div>
          <div className="h-10 w-48 bg-surfaceHighlight/70 rounded-xl"></div>
        </div>
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <div className="h-28 bg-surfaceHighlight/50 rounded-2xl"></div>
          <div className="h-28 bg-surfaceHighlight/50 rounded-2xl"></div>
          <div className="h-28 bg-surfaceHighlight/50 rounded-2xl"></div>
          <div className="h-28 bg-surfaceHighlight/50 rounded-2xl"></div>
        </div>
        <div className="h-96 bg-surfaceHighlight/40 rounded-2xl"></div>
      </div>
    );
  }

  if (!loan) {
    return (
      <div className="flex flex-col items-center justify-center h-full py-16 text-red-400">
        <AlertCircle className="h-12 w-12 mb-4" />
        <p>Préstamo no encontrado</p>
        <button 
          onClick={() => navigate('/loans')}
          className="mt-4 px-4 py-2 bg-surfaceHighlight rounded-lg text-main hover:bg-surfaceHighlight/80 transition-colors"
        >
          Volver a Préstamos
        </button>
      </div>
    );
  }

  const handleOpenRefinanciar = () => {
    setRefinanciarForm({
      idPrestamoAnterior: loanId,
      cantidadCuotasNuevas: 12,
      nuevaTasaInteres: loan.tasaInteres || 5,
      idSistAmortizacion: loan.idSistAmortizacion || 1,
      frecuenciaPago: loan.frecuenciaPago || 1,
      descuentoQuitaMora: 0,
      fecha1erVencimiento: new Date(new Date().setMonth(new Date().getMonth() + 1)).toISOString().split('T')[0]
    });
    setIsRefinanciarOpen(true);
  };

  return (
    <div className="space-y-6 max-w-7xl mx-auto">
      {/* Header */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div className="flex items-center gap-4">
          <button 
            onClick={() => navigate('/loans')}
            className="p-2 hover:bg-surfaceHighlight rounded-full transition-colors text-muted hover:text-main"
          >
            <ArrowLeft className="h-6 w-6" />
          </button>
          <div>
            <div className="flex items-center gap-3 flex-wrap">
              <h1 className="text-2xl font-bold text-main">Préstamo #{loan.idPrestamo}</h1>
              {isEditingAlias ? (
                <div className="flex items-center gap-2">
                  <input
                    type="text"
                    value={aliasInput}
                    onChange={(e) => setAliasInput(e.target.value)}
                    className="bg-surface/50 border border-border rounded px-2 py-1 text-sm text-main w-40"
                    placeholder="Alias..."
                    autoFocus
                    onKeyDown={(e) => {
                      if (e.key === 'Enter') handleSaveAlias();
                      if (e.key === 'Escape') setIsEditingAlias(false);
                    }}
                  />
                  <button onClick={handleSaveAlias} className="p-1 text-green-500 hover:bg-green-500/10 rounded">
                    <Save className="h-4 w-4" />
                  </button>
                  <button onClick={() => setIsEditingAlias(false)} className="p-1 text-red-500 hover:bg-red-500/10 rounded">
                    <X className="h-4 w-4" />
                  </button>
                </div>
              ) : (
                <div className="flex items-center gap-2 cursor-pointer group" onClick={() => {
                    setAliasInput(getAlias(loan.idPrestamo || 0));
                    setIsEditingAlias(true);
                  }}>
                  {getAlias(loan.idPrestamo || 0) ? (
                    <span className="px-2 py-0.5 rounded bg-primary-500/10 text-primary-500 text-sm font-medium italic flex items-center gap-2 hover:bg-primary-500/20 transition-colors">
                      {getAlias(loan.idPrestamo || 0)}
                      <Edit2 className="h-3 w-3 opacity-50 group-hover:opacity-100" />
                    </span>
                  ) : (
                    <span className="text-sm text-muted hover:text-primary-500 flex items-center gap-1 transition-colors border border-dashed border-border px-2 py-0.5 rounded hover:border-primary-500/50 hover:bg-surfaceHighlight">
                       <Edit2 className="h-3 w-3" />
                       <span className="italic">Agregar alias</span>
                    </span>
                  )}
                </div>
              )}
            </div>
            <p className="text-muted text-sm mt-0.5">Cliente: {loan.nombrePrestatario} (DNI: {loan.dniPrestatario})</p>
          </div>
        </div>
        
        {/* Action Buttons */}
        <div className="flex items-center gap-2 flex-wrap">
          {/* Captura de Firma Digital */}
          <button
            onClick={() => setIsSignatureModalOpen(true)}
            className={`flex items-center gap-1.5 px-3 py-2 rounded-lg transition-colors border text-xs font-semibold ${
              digitalSignatureUrl
                ? 'bg-emerald-500/15 border-emerald-500/40 text-emerald-400'
                : 'bg-surfaceHighlight hover:bg-border text-main border-border'
            }`}
            title="Firmar digitalmente contrato y pagaré en pantalla táctil"
          >
            <PenTool className="h-4 w-4 text-emerald-400" />
            <span>{digitalSignatureUrl ? '✓ Firma Registrada' : 'Firmar en Pantalla'}</span>
          </button>

          {/* Contrato de Mutuo */}
          <button
            onClick={() => exportLoanContractPDF(loan, borrower, lender, installments || [], digitalSignatureUrl || undefined)}
            className="flex items-center gap-1.5 px-3 py-2 bg-surfaceHighlight hover:bg-border text-main rounded-lg transition-colors border border-border text-xs font-semibold"
            title="Descargar Contrato Legal de Mutuo"
          >
            <FileSignature className="h-4 w-4 text-purple-400" />
            <span>Contrato Legal</span>
          </button>

          {/* Pagaré */}
          <button
            onClick={() => exportPromissoryNotePDF(loan, borrower, lender, digitalSignatureUrl || undefined)}
            className="flex items-center gap-1.5 px-3 py-2 bg-surfaceHighlight hover:bg-border text-main rounded-lg transition-colors border border-border text-xs font-semibold"
            title="Descargar Pagaré a la Vista"
          >
            <FileCheck2 className="h-4 w-4 text-amber-400" />
            <span>Pagaré Legal</span>
          </button>

          {/* Cobro Rápido en Cascada */}
          {loan.idEstado === LoanStatus.Active && (
            <button
              onClick={() => {
                const totalPendiente = installments
                  ?.filter(i => i.idEstado !== InstallmentStatus.Paid)
                  .reduce((acc, i) => acc + (i.saldoPendiente ?? i.monto), 0) || 0;
                setCascadaMonto(totalPendiente > 0 ? totalPendiente : loan.montoOtorgado);
                setCascadaMedioPago(1);
                setCascadaObservaciones('');
                setIsCascadaModalOpen(true);
              }}
              className="flex items-center gap-1.5 px-3 py-2 bg-gradient-to-r from-emerald-600 to-teal-600 hover:from-emerald-500 hover:to-teal-500 text-white rounded-lg transition-all text-xs font-bold shadow-md shadow-emerald-500/20"
              title="Cobro rápido con distribución inteligente en cascada sobre cuotas vencidas y pendientes"
            >
              <DollarSign className="h-4 w-4" />
              <span>Cobro en Cascada</span>
            </button>
          )}

          {/* Refinanciación */}
          {loan.idEstado === LoanStatus.Active && (
            <button
              onClick={handleOpenRefinanciar}
              className="flex items-center gap-1.5 px-3 py-2 bg-blue-500/10 hover:bg-blue-500/20 text-blue-400 rounded-lg transition-colors border border-blue-500/30 text-xs font-semibold"
              title="Refinanciar deuda en mora o activa"
            >
              <RefreshCcw className="h-4 w-4" />
              <span>Refinanciar</span>
            </button>
          )}

          {/* Liquidación Anticipada / Payoff */}
          {loan.idEstado === LoanStatus.Active && (
            <button
              onClick={() => {
                setPayoffDiscountMora(0);
                setPayoffPaymentMethod(1);
                setPayoffNotes('');
                setIsPayoffModalOpen(true);
              }}
              className="flex items-center gap-1.5 px-3 py-2 bg-emerald-500/10 hover:bg-emerald-500/20 text-emerald-400 rounded-lg transition-colors border border-emerald-500/30 text-xs font-semibold shadow-sm"
              title="Liquidación anticipada total con descuento de intereses futuros y libre deuda"
            >
              <ShieldCheck className="h-4 w-4 text-emerald-400" />
              <span>Liquidación / Libre Deuda</span>
            </button>
          )}

          {/* Certificado Libre Deuda (si ya está finalizado) */}
          {loan.idEstado === LoanStatus.Finished && (
            <button
              onClick={() => exportDebtFreeCertificatePDF(loan, borrower, lender)}
              className="flex items-center gap-1.5 px-3 py-2 bg-emerald-500/10 hover:bg-emerald-500/20 text-emerald-400 rounded-lg transition-colors border border-emerald-500/30 text-xs font-semibold shadow-sm"
              title="Descargar Certificado Oficial de Libre Deuda"
            >
              <ShieldCheck className="h-4 w-4 text-emerald-400" />
              <span>Certificado Libre Deuda</span>
            </button>
          )}

          {/* Adelantar Cuota */}
          {(loan.idEstado === LoanStatus.Active && lastPendingInstallment) && (
            <button
              onClick={() => {
                setSelectedInstallment(lastPendingInstallment);
                setIsAdvancePayment(true);
                setIsPaymentModalOpen(true);
              }}
              className="flex items-center gap-1.5 px-3 py-2 bg-yellow-500/10 hover:bg-yellow-500/20 text-yellow-500 rounded-lg transition-colors border border-yellow-500/20 text-xs font-semibold"
            >
              <Zap className="h-4 w-4" />
              <span>Adelantar</span>
            </button>
          )}

          {/* Eliminar */}
          {(loan.idEstado === LoanStatus.Active || loan.idEstado === LoanStatus.Finished) && (
            <button
              onClick={() => setIsDeleteModalOpen(true)}
              className="p-2 bg-red-500/10 hover:bg-red-500/20 text-red-500 rounded-lg transition-colors border border-red-500/20"
              title="Eliminar préstamo"
            >
              <Trash2 className="h-4 w-4" />
            </button>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        {/* Loan Info Card */}
        <div className="glass-panel p-6 rounded-xl border border-border space-y-6">
          <div className="space-y-4">
            <h2 className="text-lg font-semibold text-main flex items-center gap-2">
              <PieChart className="h-5 w-5 text-primary-500" />
              Información General
            </h2>
            <div className="space-y-3 text-sm">
              <div className="flex justify-between">
                <span className="text-muted">Cliente</span>
                <span className="text-main font-medium">{loan.nombrePrestatario}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted">DNI</span>
                <span className="text-main font-mono">{loan.dniPrestatario}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted">Monto Otorgado</span>
                <span className="text-main font-medium font-mono">{formatCurrency(loan.montoOtorgado, loan.moneda)}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted">Tasa Interés</span>
                <span className="text-main font-medium">{loan.tasaInteres}% ({getPaymentFrequencyLabel(loan.frecuenciaPago || 1)})</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted">Frecuencia de Cobro</span>
                <span className="text-main font-medium">{getPaymentFrequencyLabel(loan.frecuenciaPago || 1)}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-muted">Fecha Otorgamiento</span>
                <span className="text-main font-medium">{formatDate(loan.fechaOtorgamiento)}</span>
              </div>
              <div className="flex justify-between items-center">
                <span className="text-muted">Estado</span>
                <StatusBadge variant={
                  loan.idEstado === LoanStatus.Active ? 'success' : 
                  loan.idEstado === LoanStatus.Finished ? 'default' : 
                  loan.idEstado === LoanStatus.Refinanced ? 'warning' :
                  loan.idEstado === LoanStatus.Deleted ? 'error' : 'default'
                }>
                  {getLoanStatusLabel(loan.idEstado)}
                </StatusBadge>
              </div>
            </div>
          </div>

          {summary && (
            <div className="space-y-4 pt-4 border-t border-border">
              <h2 className="text-lg font-semibold text-main flex items-center gap-2">
                <Clock className="h-5 w-5 text-primary-500" />
                Estadísticas de Cobro
              </h2>
              <div className="space-y-3 text-sm">
                <div className="flex justify-between">
                  <span className="text-muted">Cuotas Totales</span>
                  <span className="text-main font-medium">{summary.cantidadCuotasOriginales}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-muted">Cuotas Pagadas</span>
                  <span className="text-emerald-400 font-medium">{summary.cantidadCuotasEfectivas}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-muted">Cuotas Restantes</span>
                  <span className="text-main font-medium">{Math.max(0, summary.cantidadCuotasOriginales - summary.cantidadCuotasEfectivas)}</span>
                </div>
              </div>
            </div>
          )}

          {/* Credit Score & Risk Analysis Widget */}
          <div className="pt-2">
            <CreditScoreWidget
              dni={loan.dniPrestatario}
              cuotaEstimada={installments?.[0]?.monto}
              montoSolicitado={loan.montoOtorgado}
            />
          </div>
        </div>

        {/* Right Section: Tabs (Cuotas / Timeline) */}
        <div className="md:col-span-2 space-y-4">
          {/* Tabs Selector */}
          <div className="flex items-center gap-2 border-b border-border pb-2">
            <button
              onClick={() => setActiveTab('cuotas')}
              className={`flex items-center gap-2 px-4 py-2 rounded-xl text-sm font-semibold transition-all ${
                activeTab === 'cuotas'
                  ? 'bg-primary-500/15 text-primary-400 border border-primary-500/30'
                  : 'text-muted hover:text-main hover:bg-surfaceHighlight'
              }`}
            >
              <Calendar className="w-4 h-4" />
              <span>Plan de Cuotas ({installments?.length || 0})</span>
            </button>

            <button
              onClick={() => setActiveTab('timeline')}
              className={`flex items-center gap-2 px-4 py-2 rounded-xl text-sm font-semibold transition-all ${
                activeTab === 'timeline'
                  ? 'bg-primary-500/15 text-primary-400 border border-primary-500/30'
                  : 'text-muted hover:text-main hover:bg-surfaceHighlight'
              }`}
            >
              <History className="w-4 h-4" />
              <span>Línea de Tiempo & Trazabilidad</span>
            </button>
          </div>

          {activeTab === 'timeline' ? (
            <LoanTimeline 
              loan={loan} 
              installments={installments || []} 
            />
          ) : (
            <div className="glass-panel rounded-xl border border-border overflow-hidden">
              <div className="p-6 border-b border-border flex items-center justify-between">
                <h2 className="text-lg font-semibold text-main flex items-center gap-2">
                  <Calendar className="h-5 w-5 text-primary-500" />
                  Plan de Cuotas
                </h2>
                <span className="text-xs text-muted">
                  Frecuencia: {getPaymentFrequencyLabel(loan.frecuenciaPago || 1)}
                </span>
              </div>
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="bg-surfaceHighlight text-muted">
                    <tr>
                      <th className="px-5 py-3 font-medium">#</th>
                      <th className="px-5 py-3 font-medium">Vencimiento</th>
                      <th className="px-5 py-3 font-medium">Monto</th>
                      <th className="px-5 py-3 font-medium">Saldo</th>
                      <th className="px-5 py-3 font-medium">Estado</th>
                      <th className="px-5 py-3 font-medium text-right">Acciones</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border">
                    {installments?.map((cuota) => {
                      const isPaid = cuota.idEstado === InstallmentStatus.Paid;
                      const isOverdue = cuota.idEstado === InstallmentStatus.Overdue;
                      const whatsAppLink = borrower?.telefono ? generateWhatsAppPaymentLink(
                        borrower.telefono,
                        loan.nombrePrestatario,
                        cuota.monto,
                        cuota.nroCuota,
                        loan.idPrestamo,
                        cuota.saldoPendiente,
                        lender?.nombreFantasia || 'PrestaPro'
                      ) : null;

                      return (
                        <tr key={cuota.idCuota} className="hover:bg-surfaceHighlight/50 transition-colors">
                          <td className="px-5 py-3.5 font-medium text-main font-mono">
                            {cuota.nroCuota.toString().padStart(2, '0')}/{loan.cantidadCtas}
                          </td>
                          <td className="px-5 py-3.5 text-muted">{formatDate(cuota.fecVto)}</td>
                          <td className="px-5 py-3.5 text-main font-mono font-medium">{formatCurrency(cuota.monto, loan.moneda)}</td>
                          <td className="px-5 py-3.5 text-main font-mono">{cuota.saldoPendiente ? formatCurrency(cuota.saldoPendiente, loan.moneda) : '-'}</td>
                          <td className="px-5 py-3.5">
                            <StatusBadge variant={
                              isPaid ? 'success' :
                              cuota.idEstado === InstallmentStatus.Pending ? 'warning' :
                              isOverdue ? 'error' : 'default'
                            }>
                              {getInstallmentStatusLabel(cuota.idEstado)}
                            </StatusBadge>
                          </td>
                          <td className="px-5 py-3.5 text-right flex items-center justify-end gap-2">
                            {/* WhatsApp reminder / receipt */}
                            {whatsAppLink && (
                              <a
                                href={whatsAppLink}
                                target="_blank"
                                rel="noopener noreferrer"
                                className="p-1.5 bg-emerald-500/10 text-emerald-400 hover:bg-emerald-500/20 rounded-lg transition-colors"
                                title="Enviar notificación por WhatsApp"
                              >
                                <MessageCircle className="h-4 w-4" />
                              </a>
                            )}

                            {/* Cobro Online & QR */}
                            {!isPaid && (
                              <button
                                onClick={() => {
                                  setSelectedCuotaForOnline(cuota);
                                  setIsOnlinePaymentModalOpen(true);
                                }}
                                className="p-1.5 bg-blue-500/10 text-blue-400 hover:bg-blue-500/20 rounded-lg transition-colors border border-blue-500/20"
                                title="Generar QR de Cobro Online / Link de Pago"
                              >
                                <QrCode className="h-4 w-4" />
                              </button>
                            )}

                            {/* Ticket Térmico POS */}
                            {isPaid && (
                              <button
                                onClick={() => {
                                  printThermalReceipt({
                                    idPago: cuota.idCuota,
                                    nroCuota: cuota.nroCuota,
                                    monto: cuota.monto,
                                    fechaPago: cuota.fecVto,
                                    medioPago: 'Efectivo / Transferencia',
                                    nombreCliente: loan.nombrePrestatario,
                                    dniCliente: loan.dniPrestatario,
                                    idPrestamo: loan.idPrestamo,
                                    saldoRestante: 0
                                  }, lender);
                                }}
                                className="p-1.5 bg-surfaceHighlight hover:bg-border text-muted hover:text-main rounded-lg transition-colors border border-border"
                                title="Imprimir Ticket Térmico (58mm/80mm)"
                              >
                                <Printer className="h-4 w-4 text-primary-400" />
                              </button>
                            )}

                            {!isPaid && (
                              <button
                                onClick={() => {
                                  setSelectedInstallment(cuota);
                                  setIsPaymentModalOpen(true);
                                }}
                                className="inline-flex items-center gap-1 px-2.5 py-1 bg-primary-500/10 text-primary-500 hover:bg-primary-500/20 rounded-lg text-xs font-semibold transition-colors"
                              >
                                <CreditCard className="h-3.5 w-3.5" />
                                Pagar
                              </button>
                            )}
                          </td>
                        </tr>
                      );
                    })}
                    {!installments?.length && (
                      <tr>
                        <td colSpan={6} className="px-6 py-8 text-center text-muted">
                          No hay cuotas registradas para este préstamo.
                        </td>
                      </tr>
                    )}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>
      </div>

      {/* Payment Modal */}
      <PaymentModal 
        isOpen={isPaymentModalOpen}
        onClose={() => {
          setIsPaymentModalOpen(false);
          setSelectedInstallment(null);
          setIsAdvancePayment(false);
        }}
        installment={selectedInstallment}
        isAdvance={isAdvancePayment}
        currency={loan.moneda}
      />

      {/* Modal Refinanciación */}
      {isRefinanciarOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm">
          <div className="bg-surface border border-border rounded-xl shadow-2xl max-w-lg w-full p-6 animate-in fade-in zoom-in-95">
            <h3 className="text-lg font-bold text-main mb-2 flex items-center gap-2">
              <RefreshCcw className="h-5 w-5 text-blue-400" />
              Refinanciar Préstamo #{loan.idPrestamo}
            </h3>
            <p className="text-xs text-muted mb-4">
              Consolida la deuda pendiente del cliente en una nueva operación crediticia con nuevas condiciones y plazos.
            </p>

            {isLoadingPreview ? (
              <div className="py-8 text-center text-muted">
                <div className="animate-spin rounded-full h-6 w-6 border-b-2 border-primary-500 mx-auto mb-2"></div>
                <span>Calculando liquidación de deuda...</span>
              </div>
            ) : refinanciarPreview ? (
              <div className="space-y-4">
                {/* Deuda consolidada box */}
                <div className="p-4 bg-surfaceHighlight/60 border border-border rounded-xl space-y-2 text-sm">
                  <div className="flex justify-between">
                    <span className="text-muted">Capital pendiente:</span>
                    <span className="font-mono font-medium text-main">{formatCurrency(refinanciarPreview.capitalPendiente, loan.moneda)}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-muted">Intereses compensatorios:</span>
                    <span className="font-mono font-medium text-main">{formatCurrency(refinanciarPreview.interesesPendientes, loan.moneda)}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-muted">Punitorios por mora:</span>
                    <span className="font-mono font-medium text-rose-400">+{formatCurrency(refinanciarPreview.punitoriosMora, loan.moneda)}</span>
                  </div>
                  <div className="flex justify-between border-t border-border pt-2 font-bold">
                    <span className="text-main">Deuda Total Consolidada:</span>
                    <span className="font-mono text-primary-400 text-base">{formatCurrency(refinanciarPreview.deudaTotalConsolidada, loan.moneda)}</span>
                  </div>
                </div>

                {/* Formulario de nuevos términos */}
                <form
                  onSubmit={(e) => {
                    e.preventDefault();
                    refinanciarMutation.mutate(refinanciarForm);
                  }}
                  className="space-y-3"
                >
                  <div className="grid grid-cols-2 gap-3">
                    <div>
                      <label className="block text-xs font-semibold text-muted uppercase mb-1">Quita / Descuento ($)</label>
                      <input
                        type="number"
                        step="0.01"
                        min="0"
                        placeholder="0.00"
                        value={refinanciarForm.descuentoQuitaMora || ''}
                        onChange={(e) => setRefinanciarForm({ ...refinanciarForm, descuentoQuitaMora: parseFloat(e.target.value) || 0 })}
                        className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-primary-500"
                      />
                    </div>

                    <div>
                      <label className="block text-xs font-semibold text-muted uppercase mb-1">Nueva Tasa Mensual (%)</label>
                      <input
                        type="number"
                        step="0.1"
                        min="0"
                        required
                        value={refinanciarForm.nuevaTasaInteres}
                        onChange={(e) => setRefinanciarForm({ ...refinanciarForm, nuevaTasaInteres: parseFloat(e.target.value) || 0 })}
                        className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-primary-500"
                      />
                    </div>
                  </div>

                  <div className="grid grid-cols-2 gap-3">
                    <div>
                      <label className="block text-xs font-semibold text-muted uppercase mb-1">Nuevas Cuotas</label>
                      <input
                        type="number"
                        min="1"
                        required
                        value={refinanciarForm.cantidadCuotasNuevas}
                        onChange={(e) => setRefinanciarForm({ ...refinanciarForm, cantidadCuotasNuevas: parseInt(e.target.value) || 1 })}
                        className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-primary-500"
                      />
                    </div>

                    <div>
                      <label className="block text-xs font-semibold text-muted uppercase mb-1">Frecuencia</label>
                      <select
                        value={refinanciarForm.frecuenciaPago}
                        onChange={(e) => setRefinanciarForm({ ...refinanciarForm, frecuenciaPago: parseInt(e.target.value) || 1 })}
                        className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-primary-500"
                      >
                        <option value={1}>Mensual</option>
                        <option value={2}>Quincenal</option>
                        <option value={3}>Semanal</option>
                        <option value={4}>Diario</option>
                      </select>
                    </div>
                  </div>

                  <div>
                    <label className="block text-xs font-semibold text-muted uppercase mb-1">Fecha 1er Vencimiento</label>
                    <input
                      type="date"
                      required
                      value={refinanciarForm.fecha1erVencimiento}
                      onChange={(e) => setRefinanciarForm({ ...refinanciarForm, fecha1erVencimiento: e.target.value })}
                      className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-primary-500"
                    />
                  </div>

                  {/* Saldo neto a refinanciar */}
                  <div className="p-3 bg-blue-500/10 border border-blue-500/30 rounded-lg flex justify-between items-center text-sm font-bold text-blue-400">
                    <span>Monto Nuevo Préstamo:</span>
                    <span className="text-base font-mono">
                      {formatCurrency(Math.max(0, (refinanciarPreview.deudaTotalConsolidada - (refinanciarForm.descuentoQuitaMora || 0))), loan.moneda)}
                    </span>
                  </div>

                  <div className="flex items-center justify-end gap-3 pt-3 border-t border-border">
                    <button
                      type="button"
                      onClick={() => setIsRefinanciarOpen(false)}
                      className="px-4 py-2 bg-surfaceHighlight hover:bg-border text-main rounded-lg text-sm font-medium transition-colors"
                    >
                      Cancelar
                    </button>
                    <button
                      type="submit"
                      disabled={refinanciarMutation.isPending}
                      className="px-4 py-2 bg-blue-600 hover:bg-blue-700 text-white rounded-lg text-sm font-semibold transition-colors shadow-md shadow-blue-600/20 disabled:opacity-50"
                    >
                      {refinanciarMutation.isPending ? 'Procesando...' : 'Confirmar Refinanciación'}
                    </button>
                  </div>
                </form>
              </div>
            ) : null}
          </div>
        </div>
      )}

      {/* Modal Liquidación Anticipada / Payoff & Libre Deuda */}
      {isPayoffModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm animate-fade-in">
          <div className="bg-surface border border-border rounded-2xl max-w-lg w-full p-6 shadow-2xl space-y-6 max-h-[90vh] overflow-y-auto">
            <div className="flex items-center justify-between border-b border-border pb-4">
              <div className="flex items-center gap-3">
                <div className="p-2.5 bg-emerald-500/10 text-emerald-400 rounded-xl border border-emerald-500/20">
                  <ShieldCheck className="h-6 w-6" />
                </div>
                <div>
                  <h2 className="text-lg font-bold text-main">Liquidación Total / Libre Deuda</h2>
                  <p className="text-xs text-muted">Cancelación anticipada con quita de intereses no devengados</p>
                </div>
              </div>
              <button
                onClick={() => setIsPayoffModalOpen(false)}
                className="p-1 hover:bg-surfaceHighlight rounded-lg text-muted hover:text-main"
              >
                <X className="h-5 w-5" />
              </button>
            </div>

            {isLoadingPayoff ? (
              <div className="py-12 flex flex-col items-center justify-center space-y-3">
                <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-emerald-500"></div>
                <p className="text-xs text-muted">Calculando quita de intereses futuros...</p>
              </div>
            ) : payoffPreview ? (
              <div className="space-y-4">
                {/* Information Card */}
                <div className="bg-surfaceHighlight border border-border rounded-xl p-4 space-y-2.5 text-xs">
                  <div className="flex justify-between">
                    <span className="text-muted">Cuotas Pendientes:</span>
                    <span className="text-main font-bold">{payoffPreview.cuotasPendientes} de {payoffPreview.cuotasTotales} cuotas</span>
                  </div>
                  <div className="flex justify-between">
                    <span className="text-muted">Saldo Nominal Original:</span>
                    <span className="text-main line-through font-mono">{formatCurrency(payoffPreview.saldoTotalSinDescuento, loan.moneda)}</span>
                  </div>
                  <div className="flex justify-between text-emerald-400 font-semibold">
                    <span>Bonificación Intereses No Devengados:</span>
                    <span className="font-mono">- {formatCurrency(payoffPreview.interesesFuturosBonificados, loan.moneda)}</span>
                  </div>
                  {payoffPreview.moraAcumulada > 0 && (
                    <div className="flex justify-between text-red-400 font-semibold">
                      <span>Recargo por Mora Vencida:</span>
                      <span className="font-mono">+ {formatCurrency(payoffPreview.moraAcumulada, loan.moneda)}</span>
                    </div>
                  )}
                </div>

                {/* Quita adicional opcional */}
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">
                    Descuento Especial Extra / Quita Mora
                  </label>
                  <input
                    type="number"
                    min="0"
                    max={payoffPreview.totalLiquidacion}
                    value={payoffDiscountMora}
                    onChange={(e) => setPayoffDiscountMora(Math.max(0, Number(e.target.value)))}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-emerald-500"
                    placeholder="0.00"
                  />
                </div>

                {/* Medio de Pago */}
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">
                    Medio de Cobro
                  </label>
                  <select
                    value={payoffPaymentMethod}
                    onChange={(e) => setPayoffPaymentMethod(Number(e.target.value))}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-emerald-500"
                  >
                    <option value={1}>Efectivo (Caja Física)</option>
                    <option value={2}>Transferencia Bancaria</option>
                    <option value={3}>Mercado Pago / Billetera Virtual</option>
                  </select>
                </div>

                {/* Observaciones */}
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">
                    Observaciones de la Cancelación
                  </label>
                  <input
                    type="text"
                    value={payoffNotes}
                    onChange={(e) => setPayoffNotes(e.target.value)}
                    placeholder="Ej. Cancelación en efectivo por liquidación total acordada"
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-emerald-500"
                  />
                </div>

                {/* Resumen Final */}
                <div className="p-4 bg-emerald-500/10 border border-emerald-500/30 rounded-xl space-y-1">
                  <div className="flex justify-between items-center text-xs text-emerald-400 font-medium">
                    <span>Ahorro Total para el Cliente:</span>
                    <span className="font-mono font-bold">
                      {formatCurrency(payoffPreview.ahorroTotal + payoffDiscountMora, loan.moneda)}
                    </span>
                  </div>
                  <div className="flex justify-between items-center text-sm font-black text-emerald-400 pt-1 border-t border-emerald-500/20">
                    <span className="text-main">Monto Total a Cancelar:</span>
                    <span className="text-xl font-mono">
                      {formatCurrency(Math.max(0, payoffPreview.totalLiquidacion - payoffDiscountMora), loan.moneda)}
                    </span>
                  </div>
                </div>

                {/* Action Buttons */}
                <div className="flex items-center justify-end gap-3 pt-3 border-t border-border">
                  <button
                    type="button"
                    onClick={() => setIsPayoffModalOpen(false)}
                    className="px-4 py-2 bg-surfaceHighlight hover:bg-border text-main rounded-lg text-sm font-medium transition-colors"
                  >
                    Cancelar
                  </button>
                  <button
                    type="button"
                    disabled={payoffMutation.isPending}
                    onClick={() => {
                      payoffMutation.mutate({
                        idPrestamo: loanId,
                        montoLiquidacion: Math.max(0, payoffPreview.totalLiquidacion - payoffDiscountMora),
                        idMedioPago: payoffPaymentMethod,
                        descuentoQuitaMora: payoffDiscountMora,
                        observaciones: payoffNotes
                      });
                    }}
                    className="px-4 py-2 bg-emerald-600 hover:bg-emerald-500 text-white rounded-lg text-sm font-bold transition-colors shadow-lg shadow-emerald-600/20 flex items-center space-x-1.5 disabled:opacity-50"
                  >
                    <ShieldCheck className="w-4 h-4" />
                    <span>{payoffMutation.isPending ? 'Liquidando...' : 'Confirmar Liquidación y Emitir Certificado'}</span>
                  </button>
                </div>
              </div>
            ) : null}
          </div>
        </div>
      )}

      {/* Modal de Confirmación de Eliminación */}
      <ConfirmationModal
        isOpen={isDeleteModalOpen}
        onClose={() => setIsDeleteModalOpen(false)}
        onConfirm={() => deleteMutation.mutate()}
        title="¿Eliminar Préstamo?"
        message="¿Estás seguro de que deseas eliminar este préstamo? Esta acción no se puede deshacer y se borrarán todas las cuotas asociadas."
        confirmText="Sí, Eliminar"
        cancelText="Cancelar"
        variant="danger"
        isLoading={deleteMutation.isPending}
      />

      {/* Modal de Firma Digital en Pantalla */}
      <DigitalSignatureModal
        isOpen={isSignatureModalOpen}
        onClose={() => setIsSignatureModalOpen(false)}
        signatoryName={loan.nombrePrestatario}
        defaultRole="Prestatario"
        onSaveSignature={(signatureDataUrl) => {
          setDigitalSignatureUrl(signatureDataUrl);
          addToast('Firma digital registrada y vinculada a los documentos PDF.', 'success');
        }}
      />

      {/* Modal de Cobro Online / QR */}
      {selectedCuotaForOnline && (
        <OnlinePaymentModal
          isOpen={isOnlinePaymentModalOpen}
          onClose={() => {
            setIsOnlinePaymentModalOpen(false);
            setSelectedCuotaForOnline(null);
          }}
          cuota={selectedCuotaForOnline}
          loanId={loan.idPrestamo}
          onPaymentCompleted={() => {
            queryClient.invalidateQueries({ queryKey: ['loan', loanId] });
            queryClient.invalidateQueries({ queryKey: ['installments', loanId] });
          }}
        />
      )}

      {/* Modal de Cobro Rápido en Cascada */}
      {isCascadaModalOpen && (
        <div className="fixed inset-0 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4 z-50 animate-fade-in">
          <div className="bg-surface border border-border rounded-2xl max-w-lg w-full p-6 space-y-5 shadow-2xl">
            <div className="flex items-center justify-between border-b border-border pb-3">
              <div className="flex items-center space-x-2">
                <div className="w-8 h-8 rounded-lg bg-emerald-500/20 text-emerald-400 flex items-center justify-center">
                  <DollarSign className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="text-base font-bold text-main">Cobro Inteligente en Cascada</h3>
                  <p className="text-xs text-muted">Préstamo #{loan.idPrestamo} - {loan.nombrePrestatario}</p>
                </div>
              </div>
              <button
                onClick={() => setIsCascadaModalOpen(false)}
                className="text-muted hover:text-main p-1 rounded-lg hover:bg-surfaceHighlight"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="p-3 bg-primary-500/10 border border-primary-500/20 rounded-xl text-xs text-primary-300 space-y-1">
              <p className="font-semibold">⚡ ¿Cómo funciona la cascada?</p>
              <p>El importe ingresado se distribuirá automáticamente en estricto orden financiero:</p>
              <p className="font-mono text-[11px] text-muted">1° Mora acumulada → 2° Cuotas vencidas más antiguas → 3° Cuota actual → 4° Capital futuro</p>
            </div>

            <div className="space-y-4">
              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">
                  Monto Total a Cobrar
                </label>
                <div className="relative">
                  <span className="absolute left-3 top-2.5 text-muted font-bold text-sm">$</span>
                  <input
                    type="number"
                    min="1"
                    step="0.01"
                    value={cascadaMonto || ''}
                    onChange={(e) => setCascadaMonto(Math.max(0, Number(e.target.value)))}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg pl-7 pr-3 py-2 text-main text-base font-bold focus:outline-none focus:border-emerald-500 font-mono"
                    placeholder="0.00"
                    autoFocus
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">
                  Medio de Cobro
                </label>
                <select
                  value={cascadaMedioPago}
                  onChange={(e) => setCascadaMedioPago(Number(e.target.value))}
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-emerald-500"
                >
                  <option value={1}>Efectivo (Caja Física)</option>
                  <option value={2}>Transferencia Bancaria</option>
                  <option value={3}>Mercado Pago / Billetera Virtual</option>
                </select>
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">
                  Observaciones (Opcional)
                </label>
                <input
                  type="text"
                  value={cascadaObservaciones}
                  onChange={(e) => setCascadaObservaciones(e.target.value)}
                  placeholder="Ej. Cobro a domicilio en efectivo"
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-emerald-500"
                />
              </div>
            </div>

            <div className="flex items-center justify-end gap-3 pt-3 border-t border-border">
              <button
                type="button"
                onClick={() => setIsCascadaModalOpen(false)}
                className="px-4 py-2 bg-surfaceHighlight hover:bg-border text-main rounded-lg text-sm font-medium transition-colors"
              >
                Cancelar
              </button>
              <button
                type="button"
                disabled={cascadaMutation.isPending || cascadaMonto <= 0}
                onClick={() => cascadaMutation.mutate()}
                className="px-4 py-2 bg-emerald-600 hover:bg-emerald-500 text-white rounded-lg text-sm font-bold transition-colors shadow-lg shadow-emerald-600/20 flex items-center space-x-1.5 disabled:opacity-50"
              >
                <DollarSign className="w-4 h-4" />
                <span>{cascadaMutation.isPending ? 'Procesando Cascada...' : 'Confirmar Cobro en Cascada'}</span>
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

