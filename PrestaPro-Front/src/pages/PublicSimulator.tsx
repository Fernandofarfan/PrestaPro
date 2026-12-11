import { useState, useEffect } from 'react';
import { 
  Calculator, 
  Sparkles, 
  ShieldCheck, 
  CheckCircle2, 
  MessageCircle} from 'lucide-react';
import { simulateLoan } from '../services/loanService';
import { formatCurrency } from '../utils/formatters';
import { SimulacionPrestamoOutputDTO } from '../types';

const TASA_MENSUAL_PUBLICA = 6;
const SISTEMA_FRANCES = 1;

export function PublicSimulator() {
  const [amount, setAmount] = useState<number>(150000);
  const [installments, setInstallments] = useState<number>(6);
  const [frequency, setFrequency] = useState<number>(1); // 1 = Mensual, 2 = Quincenal, 3 = Semanal, 4 = Diario
  const [excludeSundays, setExcludeSundays] = useState<boolean>(true);
  const [simulation, setSimulation] = useState<SimulacionPrestamoOutputDTO | null>(null);
  const [loading, setLoading] = useState<boolean>(false);

  useEffect(() => {
    let isCurrent = true;
    setLoading(true);
    const debounce = window.setTimeout(() => {
      simulateLoan({
        montoPrestamo: amount,
        cantidadCuotas: installments,
        interesMensual: TASA_MENSUAL_PUBLICA,
        idSistAmortizacion: SISTEMA_FRANCES,
        frecuenciaPago: frequency,
        excluirDomingos: excludeSundays,
        fechaInicio: new Date().toISOString().split('T')[0]
      })
        .then(data => {
          if (isCurrent) setSimulation(data);
        })
        .catch(() => {
          if (isCurrent) setSimulation(null);
        })
        .finally(() => {
          if (isCurrent) setLoading(false);
        });
    }, 300);

    return () => {
      isCurrent = false;
      window.clearTimeout(debounce);
    };
  }, [amount, installments, frequency, excludeSundays]);

  const handleWhatsAppContact = () => {
    if (!simulation) return;
    const freqLabel = frequency === 4 ? 'Diarias' : frequency === 3 ? 'Semanales' : frequency === 2 ? 'Quincenales' : 'Mensuales';
    const text = `Hola! 👋 Estuve simulando un crédito en su portal web con las siguientes condiciones:\n\n` +
      `💰 *Monto Solicitado:* ${formatCurrency(amount)}\n` +
      `📅 *Plan:* ${installments} cuotas ${freqLabel}\n` +
      `💵 *Valor Cuota Estimada:* ${formatCurrency(simulation.montoCuota)}\n` +
      `📊 *Total a Devolver:* ${formatCurrency(simulation.totalAPagar)}\n\n` +
      `¿Me podrían asesorar para iniciar la solicitud formal? ¡Muchas gracias!`;

    const encoded = encodeURIComponent(text);
    window.open(`https://wa.me/?text=${encoded}`, '_blank');
  };

  return (
    <div className="min-h-screen bg-background text-main selection:bg-primary-500/30 flex flex-col justify-between">
      {/* Top Navbar */}
      <header className="border-b border-border bg-surface/80 backdrop-blur-md sticky top-0 z-30 px-6 py-4 flex items-center justify-between">
        <div className="flex items-center space-x-3">
          <div className="w-9 h-9 rounded-xl bg-gradient-to-tr from-primary-600 to-indigo-500 flex items-center justify-center shadow-lg shadow-primary-500/20 text-white font-extrabold text-lg">
            P
          </div>
          <div>
            <span className="text-xl font-black tracking-tight text-main">PrestaPro</span>
            <span className="text-[10px] block uppercase tracking-widest text-primary-400 font-bold -mt-0.5">Simulador Financiero</span>
          </div>
        </div>

        <button
          onClick={handleWhatsAppContact}
          className="px-4 py-2 bg-emerald-600 hover:bg-emerald-500 text-white text-xs font-bold rounded-xl transition-all shadow-lg shadow-emerald-600/20 flex items-center space-x-1.5"
        >
          <MessageCircle className="w-4 h-4" />
          <span className="hidden sm:inline">Hablar con un Asesor</span>
          <span className="sm:hidden">Consultar</span>
        </button>
      </header>

      {/* Main Section */}
      <main className="max-w-6xl mx-auto w-full p-4 md:p-8 space-y-8 flex-1">
        <div className="text-center max-w-2xl mx-auto space-y-2">
          <span className="inline-flex items-center space-x-1.5 px-3.5 py-1 rounded-full bg-primary-500/10 text-primary-400 text-xs font-extrabold border border-primary-500/20">
            <Sparkles className="w-3.5 h-3.5" />
            <span>Cotizador Digital en Vivo</span>
          </span>
          <h1 className="text-3xl md:text-4xl font-black text-main tracking-tight">
            Simulá tu Préstamo a Medida
          </h1>
          <p className="text-xs md:text-sm text-muted">
            Transparencia total sin comisiones ocultas. Seleccioná el monto, la frecuencia y calculá tu cuota al instante.
          </p>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
          {/* Controls Panel (Left) */}
          <div className="lg:col-span-7 bg-surface border border-border rounded-3xl p-6 md:p-8 shadow-xl space-y-6">
            <h2 className="text-base font-bold text-main flex items-center gap-2">
              <Calculator className="w-5 h-5 text-primary-400" />
              <span>Configuración del Crédito</span>
            </h2>

            {/* Loan Amount Slider */}
            <div className="space-y-3">
              <div className="flex items-center justify-between">
                <label className="text-xs font-bold text-muted uppercase tracking-wider">Monto a Solicitar</label>
                <span className="text-xl font-black text-primary-400">{formatCurrency(amount)}</span>
              </div>
              <input
                type="range"
                min="10000"
                max="1500000"
                step="5000"
                value={amount}
                onChange={e => setAmount(Number(e.target.value))}
                className="w-full h-2 bg-surfaceHighlight rounded-lg appearance-none cursor-pointer accent-primary-500"
              />
              <div className="flex justify-between text-[11px] text-muted font-semibold">
                <span>$10.000</span>
                <span>$750.000</span>
                <span>$1.500.000</span>
              </div>
            </div>

            {/* Installments Slider */}
            <div className="space-y-3 pt-2">
              <div className="flex items-center justify-between">
                <label className="text-xs font-bold text-muted uppercase tracking-wider">Plazo en Cuotas</label>
                <span className="text-xl font-black text-main">{installments} Cuotas</span>
              </div>
              <input
                type="range"
                min="1"
                max="36"
                step="1"
                value={installments}
                onChange={e => setInstallments(Number(e.target.value))}
                className="w-full h-2 bg-surfaceHighlight rounded-lg appearance-none cursor-pointer accent-primary-500"
              />
              <div className="flex justify-between text-[11px] text-muted font-semibold">
                <span>1 Cuota</span>
                <span>18 Cuotas</span>
                <span>36 Cuotas</span>
              </div>
            </div>

            {/* Frequency Selector */}
            <div className="space-y-2 pt-2">
              <label className="text-xs font-bold text-muted uppercase tracking-wider">Frecuencia de Pago</label>
              <div className="grid grid-cols-2 sm:grid-cols-4 gap-2">
                {[
                  { id: 1, label: 'Mensual' },
                  { id: 2, label: 'Quincenal' },
                  { id: 3, label: 'Semanal' },
                  { id: 4, label: 'Diario' },
                ].map(f => (
                  <button
                    key={f.id}
                    type="button"
                    onClick={() => setFrequency(f.id)}
                    className={`py-2.5 px-3 rounded-xl font-bold text-xs border transition-all ${
                      frequency === f.id
                        ? 'bg-primary-600 text-white border-primary-500 shadow-md shadow-primary-500/20'
                        : 'bg-surfaceHighlight border-border text-muted hover:text-main'
                    }`}
                  >
                    {f.label}
                  </button>
                ))}
              </div>
            </div>

            {/* Sunday Exclusion Switch */}
            {(frequency === 4 || frequency === 3) && (
              <div className="flex items-center justify-between p-3.5 bg-surfaceHighlight border border-border rounded-2xl">
                <div>
                  <span className="text-xs font-bold text-main block">Excluir Domingos y No Hábiles</span>
                  <span className="text-[10px] text-muted">Ajusta los cobros automáticamente a días comerciales.</span>
                </div>
                <button
                  type="button"
                  onClick={() => setExcludeSundays(!excludeSundays)}
                  className={`w-11 h-6 rounded-full transition-colors relative flex items-center p-1 ${
                    excludeSundays ? 'bg-primary-600' : 'bg-border'
                  }`}
                >
                  <div
                    className={`w-4 h-4 rounded-full bg-white transition-transform ${
                      excludeSundays ? 'translate-x-5' : 'translate-x-0'
                    }`}
                  />
                </button>
              </div>
            )}
          </div>

          {/* Result Card (Right) */}
          <div className="lg:col-span-5 space-y-6">
            <div
              aria-busy={loading}
              aria-live="polite"
              className={`bg-gradient-to-b from-surface to-surfaceHighlight border border-primary-500/30 rounded-3xl p-6 md:p-8 shadow-2xl space-y-6 relative overflow-hidden transition-opacity ${loading ? 'opacity-70' : 'opacity-100'}`}
            >
              <div className="absolute -right-8 -top-8 w-36 h-36 bg-primary-500/10 rounded-full blur-2xl pointer-events-none" />

              <div>
                <span className="text-xs text-primary-400 font-bold uppercase tracking-wider">Tu Cuota Estimada</span>
                <div className="text-4xl font-black text-main mt-1 tracking-tight">
                  {simulation ? formatCurrency(simulation.montoCuota) : '...'}
                  <span className="text-xs font-medium text-muted ml-2">/ por cuota</span>
                </div>
              </div>

              <div className="space-y-3 text-xs border-t border-border pt-4">
                <div className="flex justify-between py-1">
                  <span className="text-muted">Monto Solicitado:</span>
                  <span className="font-bold text-main">{formatCurrency(amount)}</span>
                </div>
                <div className="flex justify-between py-1">
                  <span className="text-muted">Total a Devolver:</span>
                  <span className="font-extrabold text-secondary-400">
                    {simulation ? formatCurrency(simulation.totalAPagar) : '...'}
                  </span>
                </div>
                <div className="flex justify-between py-1">
                  <span className="text-muted">Plazo Total:</span>
                  <span className="font-bold text-main">{installments} Cuotas</span>
                </div>
                <div className="flex justify-between py-1">
                  <span className="text-muted">Sistema de Amortización:</span>
                  <span className="font-medium text-main">Francés (Cuota Fija)</span>
                </div>
              </div>

              <div className="pt-2 space-y-3">
                <button
                  onClick={handleWhatsAppContact}
                  className="w-full py-4 bg-emerald-600 hover:bg-emerald-500 text-white font-extrabold text-sm rounded-2xl transition-all shadow-xl shadow-emerald-600/30 flex items-center justify-center space-x-2"
                >
                  <MessageCircle className="w-5 h-5" />
                  <span>Pedir este Préstamo por WhatsApp</span>
                </button>

                <p className="text-[10px] text-center text-muted">
                  * Aprobación sujeta a verificación crediticia y presentación de documentación básica.
                </p>
              </div>
            </div>

            {/* Quick Benefits */}
            <div className="grid grid-cols-2 gap-3">
              <div className="p-4 bg-surface border border-border rounded-2xl flex items-start space-x-3">
                <CheckCircle2 className="w-5 h-5 text-emerald-400 shrink-0 mt-0.5" />
                <div>
                  <h4 className="text-xs font-bold text-main">Sin Papeleos</h4>
                  <p className="text-[10px] text-muted mt-0.5">Gestión 100% digital</p>
                </div>
              </div>

              <div className="p-4 bg-surface border border-border rounded-2xl flex items-start space-x-3">
                <ShieldCheck className="w-5 h-5 text-primary-400 shrink-0 mt-0.5" />
                <div>
                  <h4 className="text-xs font-bold text-main">Comprobante Oficial</h4>
                  <p className="text-[10px] text-muted mt-0.5">Recibos con QR</p>
                </div>
              </div>
            </div>
          </div>
        </div>
      </main>

      {/* Footer */}
      <footer className="border-t border-border py-6 px-4 text-center text-xs text-muted">
        © {new Date().getFullYear()} PrestaPro Financial Platform. Todos los derechos reservados.
      </footer>
    </div>
  );
}
