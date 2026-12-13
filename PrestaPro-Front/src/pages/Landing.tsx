import { Link } from 'react-router-dom';
import {
  ArrowRight, Calculator, FileText, MessageCircle, ShieldCheck,
  Smartphone, Wallet, Users, Check, Banknote, Route, Award
} from 'lucide-react';

const planes = [
  {
    nombre: 'Starter',
    precio: 'US$ 19',
    periodo: '/mes',
    descripcion: 'Para prestamistas individuales y pequeños negocios.',
    limite: 'Hasta 50 créditos activos',
    features: [
      'Simulador de créditos y calculadora',
      'Recibos y contratos en PDF',
      'Control de caja y arqueo',
      'Portal de autogestión para clientes',
      'Respaldo y restauración de datos',
    ],
    destacado: false,
  },
  {
    nombre: 'Profesional',
    precio: 'US$ 49',
    periodo: '/mes',
    descripcion: 'Para financieras y prestamistas en crecimiento.',
    limite: 'Hasta 300 créditos activos',
    features: [
      'Todo lo de Starter',
      'Hoja de ruta de cobranza móvil (PWA offline)',
      'Impresión térmica Bluetooth de recibos',
      'Avisos por WhatsApp en 1 clic',
      'Aging de cartera y scoring crediticio',
      'Equipo de hasta 5 usuarios',
    ],
    destacado: true,
  },
  {
    nombre: 'Enterprise',
    precio: 'A consultar',
    periodo: '',
    descripcion: 'Para mutuales, cooperativas y grandes financieras.',
    limite: 'Créditos ilimitados',
    features: [
      'Todo lo de Profesional',
      'Multi-sucursal y usuarios ilimitados',
      'Bóveda con firma digital y actas',
      'Webhooks y API para integraciones',
      'Marca blanca completa',
      'Soporte con SLA',
    ],
    destacado: false,
  },
];

const features = [
  {
    icon: Wallet,
    titulo: 'Cero desvíos de fondos',
    texto: 'Arqueo ciego de caja, detección de diferencias y actas de traspaso a bóveda con firma digital y hash SHA-256.',
  },
  {
    icon: Route,
    titulo: 'Cobranzas en calle, offline',
    texto: 'Tus cobradores operan sin cobertura 4G y emiten comprobantes en impresoras portátiles Bluetooth al instante.',
  },
  {
    icon: MessageCircle,
    titulo: 'Menos morosidad',
    texto: 'Recordatorios automáticos por email y WhatsApp, cálculo de mora diaria y días de gracia configurables.',
  },
  {
    icon: Smartphone,
    titulo: 'Portal del cliente',
    texto: 'Tus clientes consultan sus cuotas, descargan recibos y solicitan renovaciones desde cualquier dispositivo.',
  },
  {
    icon: FileText,
    titulo: 'Respaldo legal inmediato',
    texto: 'Contratos de mutuo, pagarés y recibos listos para firma física o digital, con verificación pública.',
  },
  {
    icon: ShieldCheck,
    titulo: 'Tus datos, tuyos',
    texto: 'Exportá o restaurá la base completa cuando quieras. Aislamiento total entre empresas y auditoría de cada acción.',
  },
];

const herramientas = [
  { to: '/simulador', titulo: 'Simulador público', texto: 'Calculá cuotas al instante, sin registrarte.', icon: Calculator },
  { to: '/portal', titulo: 'Portal del cliente', texto: 'Acceso de tus clientes a sus créditos y pagos.', icon: Users },
  { to: '/verify', titulo: 'Verificar recibo', texto: 'Comprobá la autenticidad de un recibo de pago.', icon: Award },
];

export function Landing() {
  return (
    <div className="min-h-screen bg-background text-main">
      {/* Nav */}
      <header className="sticky top-0 z-50 border-b border-border/60 bg-background/80 backdrop-blur-md">
        <div className="mx-auto flex h-16 max-w-6xl items-center justify-between px-4">
          <div className="flex items-center gap-2">
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-gradient-to-tr from-primary-600 to-accent-pink">
              <Banknote className="h-5 w-5 text-white" />
            </div>
            <span className="text-xl font-bold tracking-tight">PrestaPro</span>
          </div>
          <nav className="flex items-center gap-2">
            <Link to="/simulador" className="hidden px-3 py-2 text-sm text-muted hover:text-main transition-colors sm:block">
              Simulador
            </Link>
            <Link to="/login" className="px-3 py-2 text-sm font-medium text-muted hover:text-main transition-colors">
              Iniciar sesión
            </Link>
            <Link
              to="/register"
              className="rounded-xl bg-gradient-to-r from-primary-600 to-accent-pink px-4 py-2 text-sm font-semibold text-white shadow-lg shadow-primary-500/25 transition-all hover:scale-[1.02]"
            >
              Probar gratis
            </Link>
          </nav>
        </div>
      </header>

      {/* Hero */}
      <section className="relative overflow-hidden">
        <div className="pointer-events-none absolute inset-0">
          <div className="absolute -top-32 left-1/4 h-96 w-96 rounded-full bg-primary-500/15 blur-[140px]" />
          <div className="absolute top-20 right-1/4 h-80 w-80 rounded-full bg-accent-pink/10 blur-[140px]" />
        </div>
        <div className="relative mx-auto max-w-6xl px-4 pb-20 pt-16 text-center md:pt-24">
          <div className="mx-auto mb-6 inline-flex items-center gap-2 rounded-full border border-primary-500/30 bg-primary-500/10 px-4 py-1.5 text-sm text-primary-300">
            <span className="h-2 w-2 rounded-full bg-emerald-400 animate-pulse" />
            14 días de prueba gratis · Sin tarjeta
          </div>
          <h1 className="mx-auto max-w-3xl text-4xl font-extrabold leading-tight tracking-tight md:text-6xl">
            El sistema de créditos que{' '}
            <span className="bg-gradient-to-r from-primary-400 to-accent-pink bg-clip-text text-transparent">
              blinda tu caja
            </span>
          </h1>
          <p className="mx-auto mt-6 max-w-2xl text-lg text-muted">
            Gestioná préstamos, cuotas, cobranzas en ruta y caja de forma profesional.
            Menos morosidad, cero desvíos y clientes que pagan solos desde el portal.
          </p>
          <div className="mt-10 flex flex-col items-center justify-center gap-4 sm:flex-row">
            <Link
              to="/register"
              className="group flex items-center gap-2 rounded-xl bg-gradient-to-r from-primary-600 to-accent-pink px-8 py-3.5 text-base font-semibold text-white shadow-xl shadow-primary-500/30 transition-all hover:scale-[1.03]"
            >
              Empezar prueba gratis
              <ArrowRight className="h-5 w-5 transition-transform group-hover:translate-x-1" />
            </Link>
            <Link
              to="/simulador"
              className="rounded-xl border border-border bg-surfaceHighlight/60 px-8 py-3.5 text-base font-semibold text-main transition-colors hover:bg-surfaceHighlight"
            >
              Probar el simulador
            </Link>
          </div>
          <p className="mt-6 text-xs text-muted">
            También disponible en modalidad on-premise con licencia para tu empresa.
          </p>
        </div>
      </section>

      {/* Features */}
      <section className="border-t border-border/60 bg-surface/30">
        <div className="mx-auto max-w-6xl px-4 py-20">
          <h2 className="text-center text-3xl font-bold">Todo lo que tu financiera necesita</h2>
          <p className="mx-auto mt-3 max-w-xl text-center text-muted">
            De la simulación del crédito al cobro en la calle, con respaldo legal y auditoría total.
          </p>
          <div className="mt-12 grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {features.map((f) => (
              <div key={f.titulo} className="glass-panel rounded-2xl p-6 transition-all hover:border-primary-500/40">
                <div className="mb-4 flex h-11 w-11 items-center justify-center rounded-xl bg-primary-500/15 text-primary-400">
                  <f.icon className="h-5 w-5" />
                </div>
                <h3 className="text-lg font-semibold">{f.titulo}</h3>
                <p className="mt-2 text-sm leading-relaxed text-muted">{f.texto}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* Plans */}
      <section className="mx-auto max-w-6xl px-4 py-20">
        <h2 className="text-center text-3xl font-bold">Planes simples, sin sorpresas</h2>
        <p className="mx-auto mt-3 max-w-xl text-center text-muted">
          Todos los planes incluyen 14 días de prueba gratis. Sin permanencia mínima.
        </p>
        <div className="mt-12 grid gap-6 lg:grid-cols-3">
          {planes.map((plan) => (
            <div
              key={plan.nombre}
              className={`relative rounded-2xl border p-8 transition-all ${
                plan.destacado
                  ? 'border-primary-500/60 bg-gradient-to-b from-primary-500/10 to-transparent shadow-xl shadow-primary-500/10'
                  : 'border-border bg-surface/50'
              }`}
            >
              {plan.destacado && (
                <span className="absolute -top-3 left-1/2 -translate-x-1/2 rounded-full bg-gradient-to-r from-primary-600 to-accent-pink px-4 py-1 text-xs font-bold text-white">
                  MÁS POPULAR
                </span>
              )}
              <h3 className="text-xl font-bold">{plan.nombre}</h3>
              <p className="mt-1 text-sm text-muted">{plan.descripcion}</p>
              <div className="mt-6">
                <span className="text-4xl font-extrabold">{plan.precio}</span>
                <span className="text-muted">{plan.periodo}</span>
              </div>
              <p className="mt-1 text-xs font-medium text-primary-400">{plan.limite}</p>
              <ul className="mt-6 space-y-3">
                {plan.features.map((feat) => (
                  <li key={feat} className="flex items-start gap-2.5 text-sm text-muted">
                    <Check className="mt-0.5 h-4 w-4 shrink-0 text-emerald-400" />
                    {feat}
                  </li>
                ))}
              </ul>
              <Link
                to="/register"
                className={`mt-8 block rounded-xl py-3 text-center text-sm font-semibold transition-all ${
                  plan.destacado
                    ? 'bg-gradient-to-r from-primary-600 to-accent-pink text-white shadow-lg shadow-primary-500/25 hover:scale-[1.02]'
                    : 'border border-border bg-surfaceHighlight/60 text-main hover:bg-surfaceHighlight'
                }`}
              >
                Probar gratis
              </Link>
            </div>
          ))}
        </div>
        <p className="mt-8 text-center text-sm text-muted">
          ¿Necesitás licencia on-premise o un plan a medida?{' '}
          <Link to="/register" className="font-medium text-primary-400 hover:text-primary-300">
            Escribinos
          </Link>
        </p>
      </section>

      {/* Herramientas públicas */}
      <section className="border-t border-border/60 bg-surface/30">
        <div className="mx-auto max-w-6xl px-4 py-16">
          <h2 className="text-center text-2xl font-bold">Herramientas públicas</h2>
          <div className="mt-10 grid gap-6 md:grid-cols-3">
            {herramientas.map((h) => (
              <Link
                key={h.to}
                to={h.to}
                className="group flex items-start gap-4 rounded-2xl border border-border bg-surface/50 p-6 transition-all hover:border-primary-500/40 hover:bg-surfaceHighlight/40"
              >
                <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-accent-purple/15 text-accent-purple">
                  <h.icon className="h-5 w-5" />
                </div>
                <div>
                  <h3 className="font-semibold group-hover:text-primary-400 transition-colors">{h.titulo}</h3>
                  <p className="mt-1 text-sm text-muted">{h.texto}</p>
                </div>
              </Link>
            ))}
          </div>
        </div>
      </section>

      {/* CTA final */}
      <section className="mx-auto max-w-6xl px-4 py-20 text-center">
        <h2 className="text-3xl font-bold">¿Listo para profesionalizar tus cobros?</h2>
        <p className="mx-auto mt-3 max-w-xl text-muted">
          Creá tu cuenta en minutos y empezá a usar PrestaPro hoy. 14 días gratis, sin tarjeta.
        </p>
        <Link
          to="/register"
          className="mt-8 inline-flex items-center gap-2 rounded-xl bg-gradient-to-r from-primary-600 to-accent-pink px-10 py-4 text-base font-semibold text-white shadow-xl shadow-primary-500/30 transition-all hover:scale-[1.03]"
        >
          Crear mi cuenta gratis
          <ArrowRight className="h-5 w-5" />
        </Link>
      </section>

      <footer className="border-t border-border/60 py-8">
        <div className="mx-auto flex max-w-6xl flex-col items-center justify-between gap-4 px-4 text-sm text-muted sm:flex-row">
          <div className="flex items-center gap-2">
            <Banknote className="h-4 w-4 text-primary-500" />
            <span className="font-semibold text-main">PrestaPro</span>
            <span>· Gestión de créditos y cobranzas</span>
          </div>
          <div className="flex gap-6">
            <Link to="/login" className="hover:text-main transition-colors">Ingresar</Link>
            <Link to="/register" className="hover:text-main transition-colors">Registrarse</Link>
            <Link to="/simulador" className="hover:text-main transition-colors">Simulador</Link>
          </div>
        </div>
      </footer>
    </div>
  );
}
