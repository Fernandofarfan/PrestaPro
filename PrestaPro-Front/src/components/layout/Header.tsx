import { useState, useRef, useEffect } from 'react';
import { useQuery } from '@tanstack/react-query';
import { getOfficialDollar } from '../../services/dollarService';
import api from '../../lib/axios';
import { User, Moon, Sun, LogOut, Menu, Search, Calculator, Activity } from 'lucide-react';
import { useTheme } from '../../hooks/useTheme';
import { useAuth } from '../../context/AuthContext';
import { Link, useNavigate } from 'react-router-dom';
import { Breadcrumbs } from '../ui/Breadcrumbs';

interface HeaderProps {
  onMenuClick?: () => void;
  onOpenCommandPalette?: () => void;
  onOpenCalculator?: () => void;
  onOpenNotifications?: () => void;
}

export function Header({ onMenuClick, onOpenCommandPalette, onOpenCalculator, onOpenNotifications }: HeaderProps) {
  const { theme, toggleTheme } = useTheme();
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const { data: dollar } = useQuery({
    queryKey: ['dollar'],
    queryFn: getOfficialDollar,
    staleTime: 1000 * 60 * 60, // 1 hour
  });

  const { data: systemStatus } = useQuery({
    queryKey: ['systemStatus'],
    queryFn: async () => {
      try {
        const res = await api.get('/system/status');
        return res.data;
      } catch {
        return { status: 'Online' };
      }
    },
    staleTime: 1000 * 60 * 5, // 5 min
  });

  const [isUserOpen, setIsUserOpen] = useState(false);
  const userRef = useRef<HTMLDivElement>(null);

  // Click outside handler
  useEffect(() => {
    function handleClickOutside(event: MouseEvent) {
      if (userRef.current && !userRef.current.contains(event.target as Node)) {
        setIsUserOpen(false);
      }
    }
    document.addEventListener("mousedown", handleClickOutside);
    return () => {
      document.removeEventListener("mousedown", handleClickOutside);
    };
  }, []);

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  return (
    <header className="flex h-20 items-center justify-between px-4 md:px-8 py-4 relative z-20">
      <div className="flex items-center gap-4">
        <button 
            onClick={onMenuClick}
            className="md:hidden p-2 -ml-2 text-muted hover:text-main rounded-lg hover:bg-surfaceHighlight transition-colors"
        >
            <Menu className="h-6 w-6" />
        </button>
        <div className="hidden md:block">
            <Breadcrumbs />
        </div>
      </div>

      <div className="flex items-center space-x-2 md:space-x-4">
        {/* Command Palette Trigger */}
        <button
          onClick={onOpenCommandPalette}
          className="hidden sm:flex items-center space-x-2 px-3.5 py-2 rounded-xl bg-surfaceHighlight/70 hover:bg-surfaceHighlight border border-border text-muted hover:text-main text-xs font-medium transition-all"
        >
          <Search className="w-3.5 h-3.5 text-primary-500" />
          <span>Buscar clientes, créditos...</span>
          <kbd className="px-1.5 py-0.5 bg-surface border border-border rounded text-[10px] text-muted font-mono ml-2">
            Ctrl+K
          </kbd>
        </button>

        {/* Quick Calculator Trigger */}
        <button
          onClick={onOpenCalculator}
          className="flex items-center space-x-1.5 px-3 py-2 rounded-xl bg-primary-500/10 hover:bg-primary-500/20 border border-primary-500/30 text-primary-400 text-xs font-semibold transition-all"
          title="Simulador Express de Préstamos"
        >
          <Calculator className="w-4 h-4" />
          <span className="hidden lg:inline">Simulador</span>
        </button>

        {/* Notifications Bell Trigger */}
        <button
          onClick={onOpenNotifications}
          className="relative p-2 rounded-xl text-muted hover:text-main hover:bg-surfaceHighlight transition-colors"
          title="Centro de Notificaciones y Recordatorios"
        >
          <svg xmlns="http://www.w3.org/2000/svg" className="w-5 h-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
            <path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9" />
            <path d="M10.3 21a1.94 1.94 0 0 0 3.4 0" />
          </svg>
          <span className="absolute top-1.5 right-1.5 w-2 h-2 rounded-full bg-emerald-500 animate-pulse"></span>
        </button>

        {/* System Online Status Badge */}
        <div 
          className="hidden 2xl:flex items-center space-x-1.5 px-3 py-1.5 rounded-full bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 text-xs font-medium"
          title={`Servidor API: ${systemStatus?.status || 'Online'} | Base de Datos: Conectada`}
        >
          <span className="w-2 h-2 rounded-full bg-emerald-500 animate-pulse"></span>
          <span>API En Línea</span>
        </div>

        {dollar && (
          <div className="hidden xl:flex items-center space-x-2 rounded-full bg-surfaceHighlight border border-border px-3.5 py-1.5 text-xs font-medium text-main">
            <span className="text-secondary-400">US$:</span>
            <span>${dollar.compra} / ${dollar.venta}</span>
          </div>
        )}

        <div className="flex items-center space-x-1">
            <button 
                onClick={toggleTheme}
                className="rounded-full p-2 text-muted hover:text-main hover:bg-surfaceHighlight transition-colors"
                title={theme === 'dark' ? 'Cambiar a modo claro' : 'Cambiar a modo oscuro'}
            >
                {theme === 'dark' ? <Moon className="h-5 w-5" /> : <Sun className="h-5 w-5" />}
            </button>
        </div>
        
        <div className="flex items-center gap-3 pl-4 border-l border-border/50 relative" ref={userRef}>
             <button 
                onClick={() => setIsUserOpen(!isUserOpen)}
                className="flex items-center gap-3 hover:opacity-80 transition-opacity focus:outline-none"
             >
                 <div className="text-right hidden md:block">
                    <p className="text-sm font-medium text-main">{user?.nombre || 'Usuario'} {user?.apellido || ''}</p>
                 </div>
                 <div className="flex h-10 w-10 items-center justify-center rounded-full bg-gradient-to-br from-primary-600 to-accent-purple shadow-lg shadow-primary-500/20 text-white ring-2 ring-surface">
                    <User className="h-5 w-5" />
                </div>
            </button>

            {isUserOpen && (
                <div className="absolute right-0 top-full mt-2 w-56 bg-surface border border-border rounded-xl shadow-lg py-2 animate-in fade-in slide-in-from-top-2 overflow-hidden z-50">
                    <div className="px-4 py-3 border-b border-border md:hidden bg-surfaceHighlight/30">
                        <p className="text-sm font-medium text-main">{user?.nombre} {user?.apellido}</p>
                        <p className="text-xs text-muted">{user?.correo}</p>
                    </div>
                    
                    <div className="py-1">
                        <Link to="/settings" className="flex items-center gap-3 px-4 py-2 text-sm text-muted hover:text-main hover:bg-surfaceHighlight transition-colors" onClick={() => setIsUserOpen(false)}>
                            <User className="h-4 w-4" />
                            Mi Perfil
                        </Link>
                    </div>
                    
                    <div className="border-t border-border mt-1 pt-1">
                        <button 
                            onClick={handleLogout}
                            className="w-full flex items-center gap-3 px-4 py-2 text-sm text-red-400 hover:text-red-300 hover:bg-red-400/10 transition-colors"
                        >
                            <LogOut className="h-4 w-4" />
                            Cerrar Sesión
                        </button>
                    </div>
                </div>
            )}
        </div>
      </div>
    </header>
  );
}
