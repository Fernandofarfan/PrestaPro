import React, { useState } from 'react';
import { 
  User, 
  Search, 
  CreditCard, 
  CheckCircle2, 
  AlertCircle, 
  Clock, 
  QrCode, 
  Download, 
  FileText, 
  ShieldCheck, 
  ArrowRight,
  LogOut,
  Sparkles,
  Phone,
  Mail,
  MapPin,
  Calendar
} from 'lucide-react';
import { getBorrowerAccount, PortalBorrowerInfo, PortalLoan, PortalCuota } from '../services/portalService';
import { formatCurrency, formatDate } from '../utils/formatters';
import { DigitalPaymentModal } from '../components/payments/DigitalPaymentModal';
import { printThermalReceipt } from '../utils/thermalPrinter';

export function BorrowerPortal() {
  const [dniInput, setDniInput] = useState<string>('');
  const [loading, setLoading] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [account, setAccount] = useState<PortalBorrowerInfo | null>(null);

  // Digital Payment Modal State
  const [digitalPaymentData, setDigitalPaymentData] = useState<{
    idCuota: number;
    idPrestamo: number;
    nroCuota: number;
    monto: number;
    moneda: string;
  } | null>(null);

  const handleSearch = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!dniInput.trim()) return;

    setLoading(true);
    setError(null);
    try {
      const data = await getBorrowerAccount(parseInt(dniInput, 10));
      setAccount(data);
    } catch (err: any) {
      setError(err?.response?.data?.message || 'No se encontró ningún cliente registrado con ese DNI.');
      setAccount(null);
    } finally {
      setLoading(false);
    }
  };

  const handleLogout = () => {
    setAccount(null);
    setDniInput('');
  };

  return (
    <div className="min-h-screen bg-background text-main flex flex-col selection:bg-primary-500/30">
      {/* Header */}
      <header className="border-b border-border bg-surface/80 backdrop-blur-md sticky top-0 z-30 px-4 py-3.5 flex items-center justify-between">
        <div className="flex items-center space-x-2.5">
          <div className="w-8 h-8 rounded-lg bg-gradient-to-tr from-primary-600 to-accent-pink flex items-center justify-center shadow-md shadow-primary-500/20 text-white font-bold">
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
          /* Login with DNI Box */
          <div className="max-w-md mx-auto my-12 bg-surface border border-border rounded-3xl p-6 md:p-8 shadow-2xl space-y-6 animate-fade-in text-center">
            <div className="w-16 h-16 mx-auto rounded-2xl bg-primary-500/15 border border-primary-500/30 text-primary-400 flex items-center justify-center">
              <User className="w-8 h-8" />
            </div>

            <div>
              <h2 className="text-xl font-bold text-main">Bienvenido a su Estado de Cuenta</h2>
              <p className="text-xs text-muted mt-1 leading-relaxed">
                Consulte sus préstamos vigentes, descargue sus comprobantes y abone sus cuotas de manera 100% digital.
              </p>
            </div>

            <form onSubmit={handleSearch} className="space-y-4 text-left">
              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1.5">
                  Ingrese su Número de DNI / CUIT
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

              {error && (
                <div className="p-3 rounded-xl bg-red-500/10 border border-red-500/30 text-red-400 text-xs flex items-center space-x-2">
                  <AlertCircle className="w-4 h-4 shrink-0" />
                  <span>{error}</span>
                </div>
              )}

              <button
                type="submit"
                disabled={loading}
                className="w-full py-3 bg-primary-600 hover:bg-primary-500 text-white font-bold text-sm rounded-xl transition-all shadow-lg shadow-primary-500/25 flex items-center justify-center space-x-2"
              >
                <span>{loading ? 'Consultando...' : 'Ver Mi Estado de Cuenta'}</span>
                <ArrowRight className="w-4 h-4" />
              </button>
            </form>

            <div className="pt-4 border-t border-border flex items-center justify-center space-x-1 text-xs text-muted">
              <ShieldCheck className="w-4 h-4 text-secondary-400" />
              <span>Transacciones seguras y encriptadas</span>
            </div>
          </div>
        ) : (
          /* Borrower Summary Dashboard */
          <div className="space-y-6 animate-fade-in">
            {/* Profile Card */}
            <div className="bg-surface border border-border rounded-2xl p-5 md:p-6 flex flex-col md:flex-row md:items-center justify-between gap-4">
              <div>
                <div className="flex items-center space-x-2">
                  <span className="text-xs px-2.5 py-0.5 rounded-full bg-secondary-500/15 text-secondary-400 border border-secondary-500/30 font-bold">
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

              <div className="bg-surfaceHighlight p-4 rounded-xl border border-border text-right shrink-0">
                <div className="text-xs text-muted uppercase font-bold">Total Préstamos</div>
                <div className="text-xl font-extrabold text-primary-400">
                  {account.prestamos.length}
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
                        <span className={`text-[10px] font-bold uppercase px-2 py-0.5 rounded-full ${
                          loan.idEstado === 1 ? 'bg-primary-500/15 text-primary-400 border border-primary-500/30' :
                          loan.idEstado === 2 ? 'bg-secondary-500/15 text-secondary-400 border border-secondary-500/30' :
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
                                  isPaid ? 'bg-secondary-500/15 text-secondary-400' :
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
                                    <Download className="w-3 h-3 text-secondary-400" />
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
