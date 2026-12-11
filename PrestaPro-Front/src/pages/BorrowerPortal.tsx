import React, { useState } from 'react';
import { 
  User, 
  AlertCircle, 
  QrCode, 
  Download, 
  ShieldCheck, 
  ArrowRight,
  LogOut,
  Sparkles,
  Phone,
  Mail,
  MapPin,
  KeyRound,
  Send,
  CheckCheck,
  X
} from 'lucide-react';
import { 
  getBorrowerAccount, 
  requestOtp, 
  solicitarRenovacionCredito, 
  PortalBorrowerInfo} from '../services/portalService';
import { formatCurrency, formatDate } from '../utils/formatters';
import { DigitalPaymentModal } from '../components/payments/DigitalPaymentModal';
import { printThermalReceipt } from '../utils/thermalPrinter';
import { useToast } from '../context/ToastContext';
import { getErrorMessage } from '../utils/apiError';

export function BorrowerPortal() {
  const { addToast } = useToast();
  const [dniInput, setDniInput] = useState<string>('');
  const [phoneInput, setPhoneInput] = useState<string>('');
  const [otpStep, setOtpStep] = useState<boolean>(false);
  const [otpCode, setOtpCode] = useState<string>('');
  const [demoOtpHint, setDemoOtpHint] = useState<string | null>(null);
  const [loading, setLoading] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [account, setAccount] = useState<PortalBorrowerInfo | null>(null);

  // Renewal Modal State
  const [isRenewalModalOpen, setIsRenewalModalOpen] = useState(false);
  const [renewalAmount, setRenewalAmount] = useState<number>(100000);
  const [renewalCuotas, setRenewalCuotas] = useState<number>(12);
  const [renewalReason, setRenewalReason] = useState<string>('Ampliación de capital de trabajo / personal');
  const [isSubmittingRenewal, setIsSubmittingRenewal] = useState(false);
  const [renewalLender, setRenewalLender] = useState<number | null>(null);

  // Digital Payment Modal State
  const [digitalPaymentData, setDigitalPaymentData] = useState<{
    idCuota: number;
    idPrestamo: number;
    nroCuota: number;
    monto: number;
    moneda: string;
  } | null>(null);

  const handleRequestOtp = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!dniInput.trim()) return;

    setLoading(true);
    setError(null);
    try {
      const res = await requestOtp(parseInt(dniInput, 10), phoneInput || undefined);
      setOtpStep(true);
      if (res.demoOtp) {
        setDemoOtpHint(res.demoOtp);
      }
      addToast('Código de verificación enviado. Ingréselo para continuar.', 'info');
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo generar el código de verificación. Verifique el DNI ingresado.'));
    } finally {
      setLoading(false);
    }
  };

  const handleVerifyAndLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!otpCode.trim()) return;

    setLoading(true);
    setError(null);
    try {
      const data = await getBorrowerAccount(parseInt(dniInput, 10), phoneInput || undefined, otpCode);
      setAccount(data);
      setOtpCode('');
      setDemoOtpHint(null);
      addToast(`¡Bienvenido/a ${data.nombre}!`, 'success');
    } catch (err) {
      setError(getErrorMessage(err, 'Código incorrecto o no se encontró el cliente.'));
    } finally {
      setLoading(false);
    }
  };

  const financieras = account?.financieras?.length
    ? account.financieras.map(f => ({ id: f.idPrestamista, nombre: f.nombre }))
    : account
      ? [...new Map(account.prestamos.map(p => [p.idPrestamista, p.financiera])).entries()].map(([id, nombre]) => ({ id, nombre }))
      : [];

  const handleSendRenewalRequest = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!account) return;

    setIsSubmittingRenewal(true);
    try {
      const res = await solicitarRenovacionCredito({
        dni: account.dni,
        idPrestamista: renewalLender ?? (financieras.length === 1 ? financieras[0].id : undefined),
        tokenSesion: account.tokenSesion,
        montoSolicitado: renewalAmount,
        cantidadCuotasSugeridas: renewalCuotas,
        motivo: renewalReason,
        telefonoContacto: account.telefono
      });

      addToast(res.mensaje || `Solicitud #${res.numeroTicket} enviada exitosamente.`, 'success');
      setIsRenewalModalOpen(false);
    } catch (err) {
      addToast(getErrorMessage(err, 'Error al enviar la solicitud de crédito.'), 'error');
    } finally {
      setIsSubmittingRenewal(false);
    }
  };

  const handleLogout = () => {
    setAccount(null);
    setDniInput('');
    setPhoneInput('');
    setOtpStep(false);
    setOtpCode('');
    setDemoOtpHint(null);
  };

  return (
    <div className="min-h-screen bg-background text-main flex flex-col selection:bg-primary-500/30">
      {/* Header */}
      <header className="border-b border-border bg-surface/80 backdrop-blur-md sticky top-0 z-30 px-4 py-3.5 flex items-center justify-between">
        <div className="flex items-center space-x-2.5">
          <div className="w-8 h-8 rounded-lg bg-gradient-to-tr from-primary-600 to-emerald-500 flex items-center justify-center shadow-md shadow-primary-500/20 text-white font-bold">
            P
          </div>
          <div>
            <h1 className="text-base font-extrabold tracking-tight text-main">PrestaPro</h1>
            <p className="text-[10px] text-muted -mt-0.5">Portal de Autogestión del Cliente</p>
          </div>
        </div>

        {account && (
          <button
            onClick={handleLogout}
            className="flex items-center space-x-1.5 px-3 py-1.5 rounded-lg border border-border bg-surfaceHighlight hover:bg-red-500/10 hover:text-red-400 hover:border-red-500/20 text-xs font-semibold text-muted transition-all"
          >
            <LogOut className="w-3.5 h-3.5" />
            <span>Salir</span>
          </button>
        )}
      </header>

      {/* Main Content */}
      <main className="flex-1 max-w-4xl w-full mx-auto p-4 md:p-6">
        {!account ? (
          /* Login with DNI & OTP Box */
          <div className="max-w-md mx-auto my-12 bg-surface border border-border rounded-3xl p-6 md:p-8 shadow-2xl space-y-6 animate-fade-in text-center">
            <div className="w-16 h-16 mx-auto rounded-2xl bg-primary-500/15 border border-primary-500/30 text-primary-400 flex items-center justify-center">
              {otpStep ? <KeyRound className="w-8 h-8" /> : <User className="w-8 h-8" />}
            </div>

            <div>
              <h2 className="text-xl font-bold text-main">
                {otpStep ? 'Validación de Seguridad' : 'Bienvenido a su Estado de Cuenta'}
              </h2>
              <p className="text-xs text-muted mt-1 leading-relaxed">
                {otpStep
                  ? 'Hemos generado su código de verificación para proteger la privacidad de sus datos.'
                  : 'Consulte sus préstamos vigentes, descargue comprobantes y abone cuotas de manera 100% digital.'}
              </p>
            </div>

            {!otpStep ? (
              <form onSubmit={handleRequestOtp} className="space-y-4 text-left">
                <div>
                  <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1.5">
                    Número de DNI / CUIT
                  </label>
                  <div className="relative">
                    <User className="w-4 h-4 absolute left-3.5 top-3.5 text-muted" />
                    <input
                      type="number"
                      placeholder="Ej: 38450123"
                      value={dniInput}
                      onChange={e => setDniInput(e.target.value)}
                      className="w-full pl-10 pr-4 py-3 bg-surfaceHighlight border border-border rounded-xl text-main font-bold focus:outline-none focus:border-primary-500 text-sm"
                      required
                    />
                  </div>
                </div>

                <div>
                  <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1.5">
                    Teléfono Móvil (Opcional)
                  </label>
                  <div className="relative">
                    <Phone className="w-4 h-4 absolute left-3.5 top-3.5 text-muted" />
                    <input
                      type="tel"
                      placeholder="Ej: 1123456789"
                      value={phoneInput}
                      onChange={e => setPhoneInput(e.target.value)}
                      className="w-full pl-10 pr-4 py-3 bg-surfaceHighlight border border-border rounded-xl text-main text-sm focus:outline-none focus:border-primary-500"
                    />
                  </div>
                </div>

                {error && (
                  <div className="p-3 rounded-xl bg-red-500/10 border border-red-500/30 text-red-400 text-xs flex items-center space-x-2">
                    <AlertCircle className="w-4 h-4 shrink-0" />
                    <span>{error}</span>
                  </div>
                )}

                <div className="space-y-2 pt-2">
                  <button
                    type="submit"
                    disabled={loading}
                    className="w-full py-3 bg-gradient-to-r from-primary-600 to-emerald-600 hover:from-primary-500 hover:to-emerald-500 text-white font-bold text-sm rounded-xl transition-all shadow-lg shadow-primary-500/25 flex items-center justify-center space-x-2"
                  >
                    <span>{loading ? 'Consultando...' : 'Acceder con Código Seguro'}</span>
                    <ArrowRight className="w-4 h-4" />
                  </button>
                </div>
              </form>
            ) : (
              <form onSubmit={handleVerifyAndLogin} className="space-y-4 text-left">
                {demoOtpHint && (
                  <div className="p-3 bg-primary-500/10 border border-primary-500/30 rounded-xl text-xs text-primary-300">
                    <p className="font-semibold">Código de prueba generado:</p>
                    <p className="font-mono text-base font-extrabold tracking-widest text-primary-400 mt-0.5">{demoOtpHint}</p>
                  </div>
                )}

                <div>
                  <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1.5">
                    Ingrese el Código de 6 Dígitos
                  </label>
                  <input
                    type="text"
                    maxLength={6}
                    inputMode="numeric"
                    autoComplete="one-time-code"
                    placeholder="123456"
                    value={otpCode}
                    onChange={e => setOtpCode(e.target.value.replace(/[^0-9]/g, ''))}
                    className="w-full text-center py-3 bg-surfaceHighlight border border-border rounded-xl text-main font-mono text-xl font-bold tracking-widest focus:outline-none focus:border-primary-500"
                    required
                  />
                </div>

                {error && (
                  <div className="p-3 rounded-xl bg-red-500/10 border border-red-500/30 text-red-400 text-xs flex items-center space-x-2">
                    <AlertCircle className="w-4 h-4 shrink-0" />
                    <span>{error}</span>
                  </div>
                )}

                <div className="flex gap-2">
                  <button
                    type="button"
                    onClick={() => setOtpStep(false)}
                    className="w-1/3 py-3 bg-surfaceHighlight hover:bg-border text-muted font-bold text-xs rounded-xl transition-all"
                  >
                    Volver
                  </button>
                  <button
                    type="submit"
                    disabled={loading}
                    className="w-2/3 py-3 bg-primary-600 hover:bg-primary-500 text-white font-bold text-sm rounded-xl transition-all shadow-lg shadow-primary-500/25 flex items-center justify-center space-x-2"
                  >
                    <span>{loading ? 'Verificando...' : 'Ingresar'}</span>
                    <CheckCheck className="w-4 h-4" />
                  </button>
                </div>
              </form>
            )}

            <div className="pt-4 border-t border-border flex items-center justify-center space-x-1 text-xs text-muted">
              <ShieldCheck className="w-4 h-4 text-emerald-400" />
              <span>Transacciones seguras y encriptadas</span>
            </div>
          </div>
        ) : (
          /* Borrower Summary Dashboard */
          <div className="space-y-6 animate-fade-in">
            {/* Profile Card & Renewal Action */}
            <div className="bg-surface border border-border rounded-2xl p-5 md:p-6 flex flex-col md:flex-row md:items-center justify-between gap-4">
              <div>
                <div className="flex items-center space-x-2">
                  <span className="text-xs px-2.5 py-0.5 rounded-full bg-emerald-500/15 text-emerald-400 border border-emerald-500/30 font-bold">
                    Cliente Activo
                  </span>
                  <span className="text-xs text-muted">DNI: {account.dni}</span>
                </div>
                <h2 className="text-xl md:text-2xl font-extrabold text-main mt-1">
                  {account.nombre} {account.apellido}
                </h2>
                <div className="flex flex-wrap items-center gap-3 text-xs text-muted mt-2">
                  {account.telefono && (
                    <span className="flex items-center gap-1">
                      <Phone className="w-3.5 h-3.5 text-primary-400" />
                      {account.telefono}
                    </span>
                  )}
                  {account.correo && (
                    <span className="flex items-center gap-1">
                      <Mail className="w-3.5 h-3.5 text-primary-400" />
                      {account.correo}
                    </span>
                  )}
                  {account.domicilio && (
                    <span className="flex items-center gap-1">
                      <MapPin className="w-3.5 h-3.5 text-primary-400" />
                      {account.domicilio}
                    </span>
                  )}
                </div>
              </div>

              <div className="flex flex-col sm:flex-row items-stretch sm:items-center gap-3">
                <button
                  onClick={() => setIsRenewalModalOpen(true)}
                  className="flex items-center justify-center gap-2 px-4 py-2.5 bg-gradient-to-r from-emerald-600 to-teal-600 hover:from-emerald-500 hover:to-teal-500 text-white rounded-xl text-xs font-bold shadow-lg shadow-emerald-500/20 transition-all"
                >
                  <Sparkles className="w-4 h-4" />
                  <span>Pedir Nuevo Crédito / Aumento</span>
                </button>

                <div className="bg-surfaceHighlight p-3 rounded-xl border border-border text-center shrink-0">
                  <div className="text-[10px] text-muted uppercase font-bold">Créditos</div>
                  <div className="text-lg font-extrabold text-primary-400">
                    {account.prestamos.length}
                  </div>
                </div>
              </div>
            </div>

            {/* Loans List */}
            <div className="space-y-4">
              <h3 className="text-base font-bold text-main">Mis Préstamos</h3>

              {account.prestamos.map(loan => (
                <div key={loan.idPrestamo} className="bg-surface border border-border rounded-2xl overflow-hidden shadow-sm">
                  {/* Loan Summary Header */}
                  <div className="p-4 md:p-5 bg-surfaceHighlight/50 border-b border-border flex flex-wrap items-center justify-between gap-3">
                    <div>
                      <div className="flex items-center space-x-2">
                        <h4 className="font-bold text-main">Crédito #{loan.idPrestamo}</h4>
                        {loan.financiera && (
                          <span className="text-[11px] font-semibold text-muted">· {loan.financiera}</span>
                        )}
                        <span className={`text-[10px] font-bold uppercase px-2 py-0.5 rounded-full ${
                          loan.idEstado === 1 ? 'bg-primary-500/15 text-primary-400 border border-primary-500/30' :
                          loan.idEstado === 2 ? 'bg-emerald-500/15 text-emerald-400 border border-emerald-500/30' :
                          'bg-amber-500/15 text-amber-400 border border-amber-500/30'
                        }`}>
                          {loan.estado}
                        </span>
                      </div>
                      <p className="text-xs text-muted mt-0.5">
                        Otorgado el {formatDate(loan.fechaOtorgamiento)} • {loan.cantidadCuotas} cuotas
                      </p>
                    </div>

                    <div className="flex items-center gap-4 text-right">
                      <div>
                        <div className="text-[10px] text-muted uppercase font-bold">Monto Original</div>
                        <div className="text-sm font-bold text-main">{formatCurrency(loan.montoOtorgado, loan.moneda)}</div>
                      </div>
                      <div>
                        <div className="text-[10px] text-muted uppercase font-bold">Saldo Pendiente</div>
                        <div className="text-sm font-extrabold text-primary-400">{formatCurrency(loan.saldoPendiente, loan.moneda)}</div>
                      </div>
                    </div>
                  </div>

                  {/* Installments Table */}
                  <div className="overflow-x-auto">
                    <table className="w-full text-left text-xs">
                      <thead className="bg-surfaceHighlight/30 text-muted">
                        <tr>
                          <th className="px-4 py-2.5 font-semibold">Cuota</th>
                          <th className="px-4 py-2.5 font-semibold">Vencimiento</th>
                          <th className="px-4 py-2.5 font-semibold">Importe</th>
                          <th className="px-4 py-2.5 font-semibold">Estado</th>
                          <th className="px-4 py-2.5 font-semibold text-right">Pago Digital</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-border">
                        {loan.cuotas.map(cuota => {
                          const isPaid = cuota.pagada;
                          const isOverdue = !isPaid && cuota.estado === 'Vencida';

                          return (
                            <tr key={cuota.idCuota} className="hover:bg-surfaceHighlight/40 transition-colors">
                              <td className="px-4 py-3 font-mono font-bold text-main">
                                #{cuota.nroCuota}/{loan.cantidadCuotas}
                              </td>
                              <td className="px-4 py-3 text-muted">
                                {formatDate(cuota.fecVto)}
                              </td>
                              <td className="px-4 py-3 font-semibold text-main">
                                {formatCurrency(cuota.monto, loan.moneda)}
                              </td>
                              <td className="px-4 py-3">
                                <span className={`inline-block px-2 py-0.5 rounded-md text-[10px] font-bold uppercase ${
                                  isPaid ? 'bg-emerald-500/15 text-emerald-400' :
                                  isOverdue ? 'bg-red-500/15 text-red-400' :
                                  'bg-amber-500/15 text-amber-400'
                                }`}>
                                  {cuota.estado}
                                </span>
                              </td>
                              <td className="px-4 py-3 text-right">
                                {isPaid ? (
                                  <button
                                    onClick={() => {
                                      printThermalReceipt({
                                        idPago: cuota.idCuota,
                                        nroCuota: cuota.nroCuota,
                                        monto: cuota.monto,
                                        fechaPago: cuota.fecVto,
                                        medioPago: 'Transferencia Digital',
                                        nombreCliente: `${account.nombre} ${account.apellido}`,
                                        dniCliente: account.dni,
                                        idPrestamo: loan.idPrestamo,
                                        saldoRestante: 0
                                      });
                                    }}
                                    className="inline-flex items-center space-x-1 px-2.5 py-1 bg-surfaceHighlight hover:bg-border rounded-lg text-[11px] font-semibold text-muted hover:text-main transition-colors border border-border"
                                  >
                                    <Download className="w-3 h-3 text-emerald-400" />
                                    <span>Recibo</span>
                                  </button>
                                ) : (
                                  <button
                                    onClick={() => {
                                      setDigitalPaymentData({
                                        idCuota: cuota.idCuota,
                                        idPrestamo: loan.idPrestamo,
                                        nroCuota: cuota.nroCuota,
                                        monto: cuota.saldoPendiente || cuota.monto,
                                        moneda: loan.moneda
                                      });
                                    }}
                                    className="inline-flex items-center space-x-1.5 px-3 py-1 bg-primary-600 hover:bg-primary-500 text-white rounded-lg text-xs font-semibold transition-all shadow-md shadow-primary-500/20"
                                  >
                                    <QrCode className="w-3.5 h-3.5" />
                                    <span>Pagar Online</span>
                                  </button>
                                )}
                              </td>
                            </tr>
                          );
                        })}
                      </tbody>
                    </table>
                  </div>
                </div>
              ))}
            </div>
          </div>
        )}
      </main>

      {/* Modal Solicitud de Renovación */}
      {isRenewalModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/70 backdrop-blur-sm animate-in fade-in">
          <div className="bg-surface border border-border rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-4">
            <div className="flex items-center justify-between border-b border-border pb-3">
              <h3 className="text-base font-bold text-main flex items-center gap-2">
                <Sparkles className="w-5 h-5 text-emerald-400" />
                Solicitar Nuevo Crédito / Renovación
              </h3>
              <button onClick={() => setIsRenewalModalOpen(false)} className="p-1 text-muted hover:text-main">
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleSendRenewalRequest} className="space-y-4 text-left text-xs">
              {financieras.length > 1 && (
                <div>
                  <label className="block font-bold text-muted uppercase mb-1">Financiera</label>
                  <select
                    required
                    value={renewalLender ?? ''}
                    onChange={e => setRenewalLender(e.target.value ? parseInt(e.target.value, 10) : null)}
                    className="w-full bg-surfaceHighlight border border-border rounded-xl p-3 text-main font-semibold"
                  >
                    <option value="">Seleccione la financiera</option>
                    {financieras.map(f => (
                      <option key={f.id} value={f.id}>{f.nombre}</option>
                    ))}
                  </select>
                </div>
              )}

              <div>
                <label className="block font-bold text-muted uppercase mb-1">Monto Solicitado ($)</label>
                <input
                  type="number"
                  min={10000}
                  step={5000}
                  required
                  value={renewalAmount}
                  onChange={e => setRenewalAmount(parseFloat(e.target.value) || 0)}
                  className="w-full bg-surfaceHighlight border border-border rounded-xl p-3 text-base font-bold font-mono text-main focus:ring-1 focus:ring-emerald-500"
                />
              </div>

              <div>
                <label className="block font-bold text-muted uppercase mb-1">Cantidad de Cuotas Sugeridas</label>
                <select
                  value={renewalCuotas}
                  onChange={e => setRenewalCuotas(parseInt(e.target.value))}
                  className="w-full bg-surfaceHighlight border border-border rounded-xl p-3 text-main font-semibold"
                >
                  <option value="6">6 cuotas</option>
                  <option value="12">12 cuotas</option>
                  <option value="18">18 cuotas</option>
                  <option value="24">24 cuotas</option>
                </select>
              </div>

              <div>
                <label className="block font-bold text-muted uppercase mb-1">Destino del Préstamo</label>
                <input
                  type="text"
                  value={renewalReason}
                  onChange={e => setRenewalReason(e.target.value)}
                  className="w-full bg-surfaceHighlight border border-border rounded-xl p-3 text-main"
                />
              </div>

              <div className="flex justify-end gap-2 pt-2 border-t border-border">
                <button
                  type="button"
                  onClick={() => setIsRenewalModalOpen(false)}
                  className="px-4 py-2 rounded-xl border border-border text-muted hover:text-main font-semibold"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={isSubmittingRenewal}
                  className="px-5 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-500 text-white font-bold shadow-lg shadow-emerald-500/20 flex items-center gap-2"
                >
                  <Send className="w-3.5 h-3.5" />
                  <span>{isSubmittingRenewal ? 'Enviando...' : 'Enviar Solicitud'}</span>
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Digital Payment Modal */}
      {digitalPaymentData && (
        <DigitalPaymentModal
          isOpen={!!digitalPaymentData}
          onClose={() => setDigitalPaymentData(null)}
          idCuota={digitalPaymentData.idCuota}
          idPrestamo={digitalPaymentData.idPrestamo}
          nroCuota={digitalPaymentData.nroCuota}
          monto={digitalPaymentData.monto}
          moneda={digitalPaymentData.moneda}
          nombreCliente={`${account?.nombre} ${account?.apellido}`}
          telefonoCliente={account?.telefono}
        />
      )}
    </div>
  );
}
