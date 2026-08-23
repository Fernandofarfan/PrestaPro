import React, { useState, useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { 
  Search, 
  CreditCard, 
  Users, 
  DollarSign, 
  MapPin, 
  Calculator, 
  Settings, 
  ShieldCheck, 
  FileText, 
  PlusCircle, 
  X, 
  ArrowRight,
  TrendingUp,
  History
} from 'lucide-react';
import { getPrestatarios } from '../../services/borrowerService';
import { getLoans } from '../../services/loanService';
import { PrestatarioDTO, PrestamoDTO } from '../../types';

interface ActionItem {
  id: string;
  title: string;
  category: 'Acciones Rápidas' | 'Navegación' | 'Finanzas';
  icon: React.ComponentType<{ className?: string }>;
  action: () => void;
  shortcut?: string;
}

export const CommandPalette: React.FC<{ isOpen: boolean; onClose: () => void }> = ({
  isOpen,
  onClose,
}) => {
  const navigate = useNavigate();
  const [query, setQuery] = useState('');
  const [selectedIndex, setSelectedIndex] = useState(0);
  const [borrowers, setBorrowers] = useState<PrestatarioDTO[]>([]);
  const [loans, setLoans] = useState<PrestamoDTO[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (isOpen) {
      setQuery('');
      setSelectedIndex(0);
      setIsLoading(true);
      Promise.all([
        getPrestatarios().catch(() => []),
        getLoans().catch(() => [])
      ]).then(([bData, lData]) => {
        setBorrowers(bData || []);
        setLoans(lData || []);
      }).finally(() => setIsLoading(false));

      setTimeout(() => inputRef.current?.focus(), 50);
    }
  }, [isOpen]);

  const quickActions: ActionItem[] = [
    {
      id: 'new-loan',
      title: 'Crear Nuevo Préstamo',
      category: 'Acciones Rápidas',
      icon: PlusCircle,
      action: () => { navigate('/loans/create'); onClose(); },
      shortcut: 'N'
    },
    {
      id: 'new-borrower',
      title: 'Registrar Nuevo Prestatario',
      category: 'Acciones Rápidas',
      icon: Users,
      action: () => { navigate('/borrowers/create'); onClose(); }
    },
    {
      id: 'cash-mgmt',
      title: 'Tesorería & Arqueo de Caja',
      category: 'Finanzas',
      icon: DollarSign,
      action: () => { navigate('/caja'); onClose(); }
    },
    {
      id: 'collection-route',
      title: 'Ruta Diaria de Cobranza (GPS)',
      category: 'Finanzas',
      icon: MapPin,
      action: () => { navigate('/cobranzas-ruta'); onClose(); }
    },
    {
      id: 'simulator',
      title: 'Simulador de Cuotas & Amortización',
      category: 'Navegación',
      icon: Calculator,
      action: () => { navigate('/calculator'); onClose(); }
    },
    {
      id: 'public-sim',
      title: 'Portal de Simulación Pública',
      category: 'Navegación',
      icon: TrendingUp,
      action: () => { navigate('/simulador'); onClose(); }
    },
    {
      id: 'audit-logs',
      title: 'Auditoría y Trazabilidad',
      category: 'Navegación',
      icon: History,
      action: () => { navigate('/audit'); onClose(); }
    },
    {
      id: 'settings',
      title: 'Configuraciones de la Empresa',
      category: 'Navegación',
      icon: Settings,
      action: () => { navigate('/settings'); onClose(); }
    }
  ];

  const filteredActions = quickActions.filter(a => 
    a.title.toLowerCase().includes(query.toLowerCase()) || 
    a.category.toLowerCase().includes(query.toLowerCase())
  );

  const filteredBorrowers = borrowers.filter(b => 
    b.nombre.toLowerCase().includes(query.toLowerCase()) ||
    b.apellido.toLowerCase().includes(query.toLowerCase()) ||
    b.dni.toString().includes(query)
  ).slice(0, 5);

  const filteredLoans = loans.filter(l => 
    l.idPrestamo.toString().includes(query) ||
    l.dniPrestatario.toString().includes(query) ||
    l.prestatarioNombre?.toLowerCase().includes(query.toLowerCase())
  ).slice(0, 5);

  const totalItems = [
    ...filteredActions.map(a => ({ type: 'action' as const, data: a })),
    ...filteredBorrowers.map(b => ({ type: 'borrower' as const, data: b })),
    ...filteredLoans.map(l => ({ type: 'loan' as const, data: l }))
  ];

  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (!isOpen) return;

      if (e.key === 'Escape') {
        onClose();
      } else if (e.key === 'ArrowDown') {
        e.preventDefault();
        setSelectedIndex(prev => (prev < totalItems.length - 1 ? prev + 1 : 0));
      } else if (e.key === 'ArrowUp') {
        e.preventDefault();
        setSelectedIndex(prev => (prev > 0 ? prev - 1 : totalItems.length - 1));
      } else if (e.key === 'Enter' && totalItems[selectedIndex]) {
        e.preventDefault();
        const item = totalItems[selectedIndex];
        if (item.type === 'action') {
          item.data.action();
        } else if (item.type === 'borrower') {
          navigate(`/borrowers/${item.data.dni}`);
          onClose();
        } else if (item.type === 'loan') {
          navigate(`/loans/${item.data.idPrestamo}`);
          onClose();
        }
      }
    };

    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [isOpen, selectedIndex, totalItems, navigate, onClose]);

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-start justify-center pt-20 p-4 bg-black/60 backdrop-blur-sm animate-in fade-in duration-150">
      <div className="w-full max-w-2xl bg-white dark:bg-slate-900 rounded-2xl shadow-2xl border border-slate-200 dark:border-slate-800 overflow-hidden flex flex-col max-h-[80vh]">
        {/* Search Header */}
        <div className="flex items-center px-4 py-3.5 border-b border-slate-200 dark:border-slate-800 bg-slate-50/50 dark:bg-slate-900/50">
          <Search className="w-5 h-5 text-indigo-500 mr-3 flex-shrink-0" />
          <input
            ref={inputRef}
            type="text"
            placeholder="Buscar prestatarios, créditos por #ID, o comandos (ej: 'Crear préstamo')..."
            value={query}
            onChange={e => {
              setQuery(e.target.value);
              setSelectedIndex(0);
            }}
            className="w-full bg-transparent text-slate-800 dark:text-slate-100 placeholder-slate-400 focus:outline-none text-sm font-medium"
          />
          <button 
            onClick={onClose}
            className="p-1 rounded-lg hover:bg-slate-200 dark:hover:bg-slate-800 text-slate-400 hover:text-slate-600 dark:hover:text-slate-200"
          >
            <X className="w-4 h-4" />
          </button>
        </div>

        {/* Results List */}
        <div className="overflow-y-auto p-2 space-y-4">
          {isLoading && totalItems.length === 0 ? (
            <div className="p-8 text-center text-sm text-slate-400">
              Cargando elementos...
            </div>
          ) : totalItems.length === 0 ? (
            <div className="p-8 text-center">
              <Search className="w-8 h-8 text-slate-300 dark:text-slate-600 mx-auto mb-2" />
              <p className="text-sm text-slate-500 dark:text-slate-400">
                No se encontraron resultados para <span className="font-semibold text-indigo-500">"{query}"</span>
              </p>
            </div>
          ) : (
            <>
              {/* Acciones Rápidas */}
              {filteredActions.length > 0 && (
                <div>
                  <div className="px-3 py-1.5 text-xs font-semibold uppercase tracking-wider text-slate-400 dark:text-slate-500">
                    Acciones Rápidas & Navegación
                  </div>
                  <div className="space-y-1">
                    {filteredActions.map((action, idx) => {
                      const isSelected = selectedIndex === idx;
                      const Icon = action.icon;
                      return (
                        <button
                          key={action.id}
                          onClick={action.action}
                          onMouseEnter={() => setSelectedIndex(idx)}
                          className={`w-full flex items-center justify-between px-3 py-2 rounded-xl text-left text-sm transition-all duration-100 ${
                            isSelected
                              ? 'bg-indigo-600 text-white font-medium shadow-md shadow-indigo-600/20'
                              : 'text-slate-700 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800'
                          }`}
                        >
                          <div className="flex items-center space-x-3">
                            <div className={`p-1.5 rounded-lg ${isSelected ? 'bg-white/20' : 'bg-indigo-50 dark:bg-indigo-950/50 text-indigo-600 dark:text-indigo-400'}`}>
                              <Icon className="w-4 h-4" />
                            </div>
                            <span>{action.title}</span>
                          </div>
                          <div className="flex items-center space-x-2">
                            <span className={`text-xs px-2 py-0.5 rounded-md ${isSelected ? 'bg-white/20 text-white' : 'bg-slate-100 dark:bg-slate-800 text-slate-400'}`}>
                              {action.category}
                            </span>
                            <ArrowRight className={`w-3.5 h-3.5 ${isSelected ? 'text-white' : 'text-slate-400'}`} />
                          </div>
                        </button>
                      );
                    })}
                  </div>
                </div>
              )}

              {/* Prestatarios Encontrados */}
              {filteredBorrowers.length > 0 && (
                <div>
                  <div className="px-3 py-1.5 text-xs font-semibold uppercase tracking-wider text-slate-400 dark:text-slate-500">
                    Prestatarios Coincidentes
                  </div>
                  <div className="space-y-1">
                    {filteredBorrowers.map((b, bIdx) => {
                      const itemIdx = filteredActions.length + bIdx;
                      const isSelected = selectedIndex === itemIdx;
                      return (
                        <button
                          key={b.dni}
                          onClick={() => { navigate(`/borrowers/${b.dni}`); onClose(); }}
                          onMouseEnter={() => setSelectedIndex(itemIdx)}
                          className={`w-full flex items-center justify-between px-3 py-2 rounded-xl text-left text-sm transition-all duration-100 ${
                            isSelected
                              ? 'bg-indigo-600 text-white font-medium shadow-md shadow-indigo-600/20'
                              : 'text-slate-700 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800'
                          }`}
                        >
                          <div className="flex items-center space-x-3">
                            <div className={`p-1.5 rounded-lg ${isSelected ? 'bg-white/20' : 'bg-emerald-50 dark:bg-emerald-950/50 text-emerald-600 dark:text-emerald-400'}`}>
                              <Users className="w-4 h-4" />
                            </div>
                            <div>
                              <div className="font-medium">{b.nombre} {b.apellido}</div>
                              <div className={`text-xs ${isSelected ? 'text-indigo-100' : 'text-slate-400'}`}>
                                DNI: {b.dni} • Tel: {b.telefono || 'Sin teléfono'}
                              </div>
                            </div>
                          </div>
                          <span className={`text-xs px-2 py-0.5 rounded-md ${isSelected ? 'bg-white/20 text-white' : 'bg-emerald-100 dark:bg-emerald-900/40 text-emerald-600 dark:text-emerald-300 font-medium'}`}>
                            Ver Perfil 360°
                          </span>
                        </button>
                      );
                    })}
                  </div>
                </div>
              )}

              {/* Préstamos Encontrados */}
              {filteredLoans.length > 0 && (
                <div>
                  <div className="px-3 py-1.5 text-xs font-semibold uppercase tracking-wider text-slate-400 dark:text-slate-500">
                    Préstamos Coincidentes
                  </div>
                  <div className="space-y-1">
                    {filteredLoans.map((l, lIdx) => {
                      const itemIdx = filteredActions.length + filteredBorrowers.length + lIdx;
                      const isSelected = selectedIndex === itemIdx;
                      return (
                        <button
                          key={l.idPrestamo}
                          onClick={() => { navigate(`/loans/${l.idPrestamo}`); onClose(); }}
                          onMouseEnter={() => setSelectedIndex(itemIdx)}
                          className={`w-full flex items-center justify-between px-3 py-2 rounded-xl text-left text-sm transition-all duration-100 ${
                            isSelected
                              ? 'bg-indigo-600 text-white font-medium shadow-md shadow-indigo-600/20'
                              : 'text-slate-700 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800'
                          }`}
                        >
                          <div className="flex items-center space-x-3">
                            <div className={`p-1.5 rounded-lg ${isSelected ? 'bg-white/20' : 'bg-blue-50 dark:bg-blue-950/50 text-blue-600 dark:text-blue-400'}`}>
                              <CreditCard className="w-4 h-4" />
                            </div>
                            <div>
                              <div className="font-medium">Préstamo #{l.idPrestamo} - {l.prestatarioNombre || `DNI: ${l.dniPrestatario}`}</div>
                              <div className={`text-xs ${isSelected ? 'text-indigo-100' : 'text-slate-400'}`}>
                                Monto: ${l.montoOtorgado?.toLocaleString()} • Saldo: ${l.saldoRestante?.toLocaleString()} • {l.cantidadCtas} cuotas
                              </div>
                            </div>
                          </div>
                          <span className={`text-xs px-2 py-0.5 rounded-md ${isSelected ? 'bg-white/20 text-white' : 'bg-blue-100 dark:bg-blue-900/40 text-blue-600 dark:text-blue-300 font-medium'}`}>
                            Ver Detalles
                          </span>
                        </button>
                      );
                    })}
                  </div>
                </div>
              )}
            </>
          )}
        </div>

        {/* Footer shortcuts */}
        <div className="px-4 py-2.5 bg-slate-100 dark:bg-slate-950 border-t border-slate-200 dark:border-slate-800 flex items-center justify-between text-xs text-slate-500 dark:text-slate-400">
          <div className="flex items-center space-x-4">
            <span className="flex items-center">
              <kbd className="px-1.5 py-0.5 bg-white dark:bg-slate-800 border border-slate-300 dark:border-slate-700 rounded shadow-xs mr-1 text-[10px] font-semibold">↑↓</kbd>
              Navegar
            </span>
            <span className="flex items-center">
              <kbd className="px-1.5 py-0.5 bg-white dark:bg-slate-800 border border-slate-300 dark:border-slate-700 rounded shadow-xs mr-1 text-[10px] font-semibold">↵</kbd>
              Seleccionar
            </span>
            <span className="flex items-center">
              <kbd className="px-1.5 py-0.5 bg-white dark:bg-slate-800 border border-slate-300 dark:border-slate-700 rounded shadow-xs mr-1 text-[10px] font-semibold">ESC</kbd>
              Cerrar
            </span>
          </div>
          <span className="text-[11px] font-semibold text-indigo-600 dark:text-indigo-400">PrestaPro Omnisearch</span>
        </div>
      </div>
    </div>
  );
};
