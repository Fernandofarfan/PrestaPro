import { Link } from 'react-router-dom';
import { AlertTriangle, Clock, CreditCard } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';

/**
 * Avisa al tenant el estado de su suscripción SaaS:
 * - Prueba: días restantes y CTA para actualizar.
 * - Vencido/Suspendido: la API ya opera en modo solo lectura o bloqueada.
 */
export function SubscriptionBanner() {
  const { user, isSuperAdmin } = useAuth();

  if (isSuperAdmin || !user) return null;

  const estado = (user.estadoSuscripcion || 'Activo').toLowerCase();
  if (estado === 'activo') return null;

  if (estado === 'prueba') {
    const dias = user.diasRestantesPrueba ?? null;
    return (
      <div className="flex items-center justify-center gap-3 px-4 py-2.5 bg-amber-500/10 border-b border-amber-500/30 text-amber-300 text-sm">
        <Clock className="w-4 h-4 shrink-0" />
        <span>
          Estás en <strong>período de prueba{dias !== null ? ` — te quedan ${dias} día${dias === 1 ? '' : 's'}` : ''}</strong>.
          {' '}Al vencer, el sistema pasa a modo solo lectura.
        </span>
        <Link to="/settings" className="font-semibold underline underline-offset-2 hover:text-amber-200 whitespace-nowrap">
          Ver planes
        </Link>
      </div>
    );
  }

  const vencido = estado === 'vencido';
  return (
    <div className={`flex items-center justify-center gap-3 px-4 py-2.5 border-b text-sm ${
      vencido
        ? 'bg-red-500/10 border-red-500/30 text-red-300'
        : 'bg-red-500/10 border-red-500/30 text-red-300'
    }`}>
      {vencido ? <AlertTriangle className="w-4 h-4 shrink-0" /> : <CreditCard className="w-4 h-4 shrink-0" />}
      <span>
        {vencido
          ? 'Tu suscripción venció: el sistema está en modo solo lectura. Podés consultar y exportar tus datos, pero no registrar operaciones nuevas.'
          : 'La suscripción de la empresa está suspendida. Contactá al administrador de la plataforma.'}
      </span>
    </div>
  );
}
