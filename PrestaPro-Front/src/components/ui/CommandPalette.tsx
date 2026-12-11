import React, { useState, useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { 
  Search, 
  UserPlus, 
  PlusCircle, 
  Calculator, 
  Wallet, 
  Users, 
  CreditCard, 
  Settings, 
  ShieldCheck, 
  ArrowRight,
  X,
  MapPin
} from 'lucide-react';
import { getBorrowers } from '../../services/borrowerService';
import { getLoans } from '../../services/loanService';
import { PrestatarioDTO, PrestamoDTO } from '../../types';
import { formatCurrency } from '../../utils/formatters';

interface CommandPaletteProps {
  isOpen: boolean;
  onClose: () => void;
}

export const CommandPalette: React.FC<CommandPaletteProps> = ({ isOpen, onClose }) => {
  const [query, setQuery] = useState('');
  const [borrowers, setBorrowers] = useState<PrestatarioDTO[]>([]);
  const [loans, setLoans] = useState<PrestamoDTO[]>([]);
  const [selectedIndex, setSelectedIndex] = useState(0);
  const [loading, setLoading] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);
  const navigate = useNavigate();

  useEffect(() => {
    if (isOpen) {
      setQuery('');
      setSelectedIndex(0);
      setTimeout(() => inputRef.current?.focus(), 50);

      // Load initial quick data
      setLoading(true);
      Promise.all([getBorrowers(), getLoans()])
        .then(([borrowersData, loansData]) => {
          setBorrowers(borrowersData || []);
          setLoans(loansData || []);
        })
        .catch(err => console.error('Error fetching command palette data:', err))
        .finally(() => setLoading(false));
    }
  }, [isOpen]);

  // Static quick actions
  const staticActions = [
    {
      id: 'action-new-loan',
      title: 'Crear Nuevo Préstamo',
      subtitle: 'Simular y desembolsar un crédito',
      icon: PlusCircle,
      action: () => { navigate('/loans/create'); onClose(); },
      category: 'Acciones Rápidas'
    },
    {
      id: 'action-new-borrower',
      title: 'Registrar Nuevo Cliente',
      subtitle: 'Dar de alta un prestatario y garante',
      icon: UserPlus,
      action: () => { navigate('/borrowers/create'); onClose(); },
      category: 'Acciones Rápidas'
    },
    {
      id: 'action-collection-routes',
      title: 'Rutas de Cobranza',
      subtitle: 'Hoja de ruta para cobradores de calle',
      icon: MapPin,
      action: () => { navigate('/cobranzas-ruta'); onClose(); },
      category: 'Acciones Rápidas'
    },
    {
      id: 'action-cash',
      title: 'Caja & Tesorería',
      subtitle: 'Arqueo diario y balance de cuentas',
      icon: Wallet,
      action: () => { navigate('/caja'); onClose(); },
      category: 'Acciones Rápidas'
    },
    {
      id: 'action-calculator',
      title: 'Simulador Financiero',
      subtitle: 'Calcular cuotas en Francés, Alemán o Directo',
      icon: Calculator,
      action: () => { navigate('/calculator'); onClose(); },
      category: 'Acciones Rápidas'
    },
    {
      id: 'action-settings',
      title: 'Configuración de Empresa',
      subtitle: 'Tasas de mora, datos fiscales y perfil',
      icon: Settings,
      action: () => { navigate('/settings'); onClose(); },
      category: 'Navegación'
    },
    {
      id: 'action-audit',
      title: 'Auditoría del Sistema',
      subtitle: 'Registro de accesos y transacciones',
      icon: ShieldCheck,
      action: () => { navigate('/audit'); onClose(); },
      category: 'Navegación'
    }
  ];

  // Filter items
  const cleanQuery = query.toLowerCase().trim();

  const filteredActions = staticActions.filter(a => 
    a.title.toLowerCase().includes(cleanQuery) || 
    a.subtitle.toLowerCase().includes(cleanQuery)
  );

  const filteredBorrowers = cleanQuery ? borrowers.filter(b => 
    b.nombre.toLowerCase().includes(cleanQuery) || 
    b.apellido.toLowerCase().includes(cleanQuery) ||
    b.dni.toString().includes(cleanQuery)
  ).slice(0, 5) : [];

  const filteredLoans = cleanQuery ? loans.filter(l => 
    l.idPrestamo?.toString().includes(cleanQuery) ||
    l.nombrePrestatario?.toLowerCase().includes(cleanQuery) ||
    l.dniPrestatario.toString().includes(cleanQuery)
  ).slice(0, 5) : [];

  const totalResults = [
    ...filteredActions.map(a => ({ type: 'action', data: a })),
    ...filteredBorrowers.map(b => ({ type: 'borrower', data: b })),
    ...filteredLoans.map(l => ({ type: 'loan', data: l }))
  ];

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Escape') {
      onClose();
    } else if (e.key === 'ArrowDown') {
      e.preventDefault();
      setSelectedIndex(prev => (prev + 1) % (totalResults.length || 1));
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      setSelectedIndex(prev => (prev - 1 + totalResults.length) % (totalResults.length || 1));
    } else if (e.key === 'Enter') {
      e.preventDefault();
      const current = totalResults[selectedIndex];
      if (current) {
        if (current.type === 'action') {
          (current.data as { action: () => void }).action();
        } else if (current.type === 'borrower') {
          navigate(`/borrowers/${(current.data as PrestatarioDTO).dni}`);
          onClose();
        } else if (current.type === 'loan') {
          navigate(`/loans/${(current.data as PrestamoDTO).idPrestamo}`);
          onClose();
        }
      }
    }
  };

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-start justify-center pt-20 p-4 bg-black/60 backdrop-blur-sm animate-fade-in">
      <div 
        className="w-full max-w-2xl bg-surface border border-border rounded-2xl shadow-2xl overflow-hidden flex flex-col max-h-[80vh]"
        onClick={e => e.stopPropagation()}
      >
        {/* Search Header */}
        <div className="flex items-center px-4 py-3.5 border-b border-border bg-surfaceHighlight/50">
          <Search className="w-5 h-5 text-primary-500 mr-3 shrink-0" />
          <input
            ref={inputRef}
            type="text"
            placeholder="Buscar clientes, préstamos por ID/DNI, o escribir una acción..."
            value={query}
            onChange={e => { setQuery(e.target.value); setSelectedIndex(0); }}
            onKeyDown={handleKeyDown}
            className="w-full bg-transparent text-main placeholder-muted focus:outline-none text-base"
          />
          <div className="flex items-center space-x-2 shrink-0">
            <kbd className="px-2 py-0.5 text-xs bg-surface border border-border rounded text-muted font-mono">ESC</kbd>
            <button onClick={onClose} className="text-muted hover:text-main p-1 rounded-lg">
              <X className="w-4 h-4" />
            </button>
          </div>
        </div>

        {/* Results List */}
        <div className="overflow-y-auto p-2 space-y-4">
          {/* Quick Actions */}
          {filteredActions.length > 0 && (
            <div>
              <div className="px-3 py-1.5 text-xs font-semibold uppercase tracking-wider text-muted">
                Acciones del Sistema
              </div>
              <div className="space-y-1">
                {filteredActions.map((action, idx) => {
                  const itemIndex = idx;
                  const isSelected = selectedIndex === itemIndex;
                  const Icon = action.icon;
                  return (
                    <button
                      key={action.id}
                      onClick={() => action.action()}
                      onMouseEnter={() => setSelectedIndex(itemIndex)}
                      className={`w-full flex items-center justify-between px-3 py-2.5 rounded-xl text-left transition-all ${
                        isSelected 
                          ? 'bg-primary-500/15 text-primary-400 border border-primary-500/30' 
                          : 'text-main hover:bg-surfaceHighlight'
                      }`}
                    >
                      <div className="flex items-center space-x-3">
                        <div className={`p-2 rounded-lg ${isSelected ? 'bg-primary-500/20 text-primary-400' : 'bg-surfaceHighlight text-muted'}`}>
                          <Icon className="w-4 h-4" />
                        </div>
                        <div>
                          <div className="font-medium text-sm text-main">{action.title}</div>
                          <div className="text-xs text-muted">{action.subtitle}</div>
                        </div>
                      </div>
                      <ArrowRight className={`w-4 h-4 text-muted transition-transform ${isSelected ? 'translate-x-1 text-primary-400' : 'opacity-0'}`} />
                    </button>
                  );
                })}
              </div>
            </div>
          )}

          {/* Borrowers Results */}
          {filteredBorrowers.length > 0 && (
            <div>
              <div className="px-3 py-1.5 text-xs font-semibold uppercase tracking-wider text-muted flex items-center justify-between">
                <span>Clientes Encontrados</span>
                <span className="text-xs font-normal">DNI o Nombre</span>
              </div>
              <div className="space-y-1">
                {filteredBorrowers.map((b, idx) => {
                  const itemIndex = filteredActions.length + idx;
                  const isSelected = selectedIndex === itemIndex;
                  return (
                    <button
                      key={b.dni}
                      onClick={() => { navigate(`/borrowers/${b.dni}`); onClose(); }}
                      onMouseEnter={() => setSelectedIndex(itemIndex)}
                      className={`w-full flex items-center justify-between px-3 py-2.5 rounded-xl text-left transition-all ${
                        isSelected 
                          ? 'bg-secondary-500/15 text-secondary-400 border border-secondary-500/30' 
                          : 'text-main hover:bg-surfaceHighlight'
                      }`}
                    >
                      <div className="flex items-center space-x-3">
                        <div className="p-2 rounded-lg bg-surfaceHighlight text-muted">
                          <Users className="w-4 h-4" />
                        </div>
                        <div>
                          <div className="font-medium text-sm text-main">{b.nombre} {b.apellido}</div>
                          <div className="text-xs text-muted">DNI: {b.dni} • Tel: {b.telefono || 'Sin teléfono'}</div>
                        </div>
                      </div>
                      <span className="text-xs px-2 py-1 bg-surface rounded border border-border text-muted">Ver Perfil</span>
                    </button>
                  );
                })}
              </div>
            </div>
          )}

          {/* Loans Results */}
          {filteredLoans.length > 0 && (
            <div>
              <div className="px-3 py-1.5 text-xs font-semibold uppercase tracking-wider text-muted flex items-center justify-between">
                <span>Préstamos</span>
                <span className="text-xs font-normal">ID o Prestatario</span>
              </div>
              <div className="space-y-1">
                {filteredLoans.map((l, idx) => {
                  const itemIndex = filteredActions.length + filteredBorrowers.length + idx;
                  const isSelected = selectedIndex === itemIndex;
                  return (
                    <button
                      key={l.idPrestamo}
                      onClick={() => { navigate(`/loans/${l.idPrestamo}`); onClose(); }}
                      onMouseEnter={() => setSelectedIndex(itemIndex)}
                      className={`w-full flex items-center justify-between px-3 py-2.5 rounded-xl text-left transition-all ${
                        isSelected 
                          ? 'bg-primary-500/15 text-primary-400 border border-primary-500/30' 
                          : 'text-main hover:bg-surfaceHighlight'
                      }`}
                    >
                      <div className="flex items-center space-x-3">
                        <div className="p-2 rounded-lg bg-surfaceHighlight text-muted">
                          <CreditCard className="w-4 h-4" />
                        </div>
                        <div>
                          <div className="font-medium text-sm text-main">Préstamo #{l.idPrestamo} - {l.nombrePrestatario}</div>
                          <div className="text-xs text-muted">{l.cantidadCtas} cuotas • Monto: {formatCurrency(l.montoOtorgado, l.moneda)}</div>
                        </div>
                      </div>
                      <span className="text-xs px-2 py-1 bg-surface rounded border border-border text-muted">Ver Cuotas</span>
                    </button>
                  );
                })}
              </div>
            </div>
          )}

          {totalResults.length === 0 && !loading && (
            <div className="py-12 text-center text-muted">
              <Search className="w-10 h-10 mx-auto mb-3 opacity-30" />
              <p className="text-sm">No se encontraron resultados para "{query}"</p>
              <p className="text-xs text-muted/70 mt-1">Pruebe buscando por DNI, apellido, número de préstamo o una acción.</p>
            </div>
          )}
        </div>

        {/* Footer */}
        <div className="px-4 py-2.5 border-t border-border bg-surfaceHighlight/30 text-xs text-muted flex items-center justify-between">
          <div className="flex items-center space-x-3">
            <span><kbd className="px-1.5 py-0.5 bg-surface border border-border rounded font-mono">↑</kbd> <kbd className="px-1.5 py-0.5 bg-surface border border-border rounded font-mono">↓</kbd> Navegar</span>
            <span><kbd className="px-1.5 py-0.5 bg-surface border border-border rounded font-mono">↵</kbd> Seleccionar</span>
          </div>
          <div>
            PrestaPro Command System
          </div>
        </div>
      </div>
    </div>
  );
};
