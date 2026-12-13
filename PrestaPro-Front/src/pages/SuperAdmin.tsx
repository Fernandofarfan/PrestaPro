import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { 
  getSuperAdminStats, 
  updateTenantPlan, 
  toggleTenantStatus, 
  updateTenantBranding 
} from '../services/superAdminService';
import { 
  TenantSummaryDTO, 
  UpdateTenantPlanRequestDTO, 
  UpdateTenantBrandingDTO 
} from '../types';
import { 
  Building2, 
  Users, 
  DollarSign, 
  TrendingUp, 
  ShieldAlert, 
  CheckCircle2, 
  XCircle, 
  Edit, 
  Palette, 
  Search, 
  Filter, 
  Sparkles, 
  Crown, 
  Activity, 
  Mail,
  Loader2,
  X
} from 'lucide-react';
import { formatCurrency } from '../utils/formatters';
import { useToast } from '../context/ToastContext';
import { getErrorMessage } from '../utils/apiError';

export function SuperAdmin() {
  const queryClient = useQueryClient();
  const { addToast } = useToast();

  const [searchTerm, setSearchTerm] = useState('');
  const [filterPlan, setFilterPlan] = useState('Todos');
  const [filterEstado, setFilterEstado] = useState('Todos');

  // Modals
  const [selectedTenantForPlan, setSelectedTenantForPlan] = useState<TenantSummaryDTO | null>(null);
  const [selectedTenantForBranding, setSelectedTenantForBranding] = useState<TenantSummaryDTO | null>(null);

  // Forms
  const [planForm, setPlanForm] = useState<UpdateTenantPlanRequestDTO>({
    idEmpresa: 0,
    planSuscripcion: 'Enterprise',
    estadoSuscripcion: 'Activo',
    fechaVencimientoSuscripcion: undefined,
    limiteCreditosActivos: 5000,
    limiteEfectivoCobrador: 250000
  });

  const [brandingForm, setBrandingForm] = useState<UpdateTenantBrandingDTO>({
    nombreFantasia: '',
    cuit: '',
    direccion: '',
    telefono: '',
    logoUrl: '',
    colorPrimario: '#10b981'
  });

  const { data: stats, isLoading, error } = useQuery({
    queryKey: ['superadmin-stats'],
    queryFn: getSuperAdminStats
  });

  const planMutation = useMutation({
    mutationFn: updateTenantPlan,
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: ['superadmin-stats'] });
      addToast(data.message || 'Plan de suscripción actualizado', 'success');
      setSelectedTenantForPlan(null);
    },
    onError: (err) => {
      addToast(getErrorMessage(err, 'Error al actualizar plan'), 'error');
    }
  });

  const toggleStatusMutation = useMutation({
    mutationFn: toggleTenantStatus,
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: ['superadmin-stats'] });
      addToast(data.message || 'Estado del inquilino actualizado', 'success');
    },
    onError: (err) => {
      addToast(getErrorMessage(err, 'Error al modificar estado'), 'error');
    }
  });

  const brandingMutation = useMutation({
    mutationFn: ({ id, dto }: { id: number; dto: UpdateTenantBrandingDTO }) => updateTenantBranding(id, dto),
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: ['superadmin-stats'] });
      addToast(data.message || 'Marca blanca guardada con éxito', 'success');
      setSelectedTenantForBranding(null);
    },
    onError: (err) => {
      addToast(getErrorMessage(err, 'Error al guardar marca blanca'), 'error');
    }
  });

  const handleOpenPlanModal = (tenant: TenantSummaryDTO) => {
    setSelectedTenantForPlan(tenant);
    setPlanForm({
      idEmpresa: tenant.idEmpresa,
      planSuscripcion: tenant.planSuscripcion,
      estadoSuscripcion: tenant.estadoSuscripcion,
      fechaVencimientoSuscripcion: tenant.fechaVencimientoSuscripcion ? tenant.fechaVencimientoSuscripcion.split('T')[0] : undefined,
      limiteCreditosActivos: tenant.limiteCreditosActivos ?? 5000,
      limiteEfectivoCobrador: tenant.limiteEfectivoCobrador ?? 250000
    });
  };

  const handleOpenBrandingModal = (tenant: TenantSummaryDTO) => {
    setSelectedTenantForBranding(tenant);
    setBrandingForm({
      nombreFantasia: tenant.nombreEmpresa,
      cuit: '',
      direccion: '',
      telefono: tenant.telefono || '',
      logoUrl: '',
      colorPrimario: '#10b981'
    });
  };

  const filteredTenants = stats?.tenants.filter((t) => {
    const matchesSearch = 
      t.nombreEmpresa.toLowerCase().includes(searchTerm.toLowerCase()) ||
      t.administradorNombre.toLowerCase().includes(searchTerm.toLowerCase()) ||
      t.administradorEmail.toLowerCase().includes(searchTerm.toLowerCase()) ||
      t.usuario.toLowerCase().includes(searchTerm.toLowerCase());
    
    const matchesPlan = filterPlan === 'Todos' || t.planSuscripcion === filterPlan;
    const matchesEstado = filterEstado === 'Todos' || (filterEstado === 'Activo' ? t.esActivo : !t.esActivo);

    return matchesSearch && matchesPlan && matchesEstado;
  }) || [];

  if (isLoading) {
    return (
      <div className="flex flex-col items-center justify-center min-h-[60vh] gap-3">
        <Loader2 className="w-8 h-8 text-primary-500 animate-spin" />
        <p className="text-sm font-semibold text-muted">Cargando Panel SuperAdmin SaaS...</p>
      </div>
    );
  }

  if (error) {
    return (
      <div className="p-8 text-center bg-rose-500/10 border border-rose-500/30 rounded-2xl text-rose-400">
        <ShieldAlert className="w-12 h-12 mx-auto mb-3" />
        <h2 className="text-lg font-bold">Acceso Denegado o Error al Cargar</h2>
        <p className="text-sm text-muted mt-1">Debe poseer permisos de Administrador Global para gestionar la red SaaS.</p>
      </div>
    );
  }

  return (
    <div className="space-y-6 animate-fadeIn pb-12">
      {/* Header */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 bg-gradient-to-r from-slate-900 via-indigo-950 to-slate-900 border border-indigo-900/50 p-6 rounded-3xl shadow-xl text-white">
        <div className="flex items-center gap-4">
          <div className="p-3.5 bg-indigo-500/20 text-indigo-400 rounded-2xl border border-indigo-500/30 shadow-inner">
            <Crown className="w-8 h-8" />
          </div>
          <div>
            <div className="flex items-center gap-2">
              <h1 className="text-2xl font-black tracking-tight">SuperAdmin Cloud Console</h1>
              <span className="px-2.5 py-0.5 rounded-full text-[11px] font-bold bg-indigo-500 text-white uppercase tracking-wider">
                Multi-Tenant
              </span>
            </div>
            <p className="text-xs text-indigo-200 mt-1">
              Monitoreo centralizado de empresas clientes, licencias SaaS, volumen de colocación y marca blanca.
            </p>
          </div>
        </div>

        <div className="flex items-center gap-3 bg-white/5 border border-white/10 px-4 py-2.5 rounded-2xl backdrop-blur-md">
          <Activity className="w-5 h-5 text-emerald-400 animate-pulse" />
          <div className="text-right">
            <span className="text-[10px] text-indigo-200 block uppercase font-bold tracking-wider">Estado de la Red</span>
            <span className="text-sm font-bold text-emerald-400">100% Operativa • Anti-Tamper</span>
          </div>
        </div>
      </div>

      {/* SaaS Global Metrics */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div className="bg-surface border border-border p-5 rounded-2xl shadow-sm space-y-2">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold text-muted uppercase tracking-wider">Empresas Inquilinas</span>
            <Building2 className="w-5 h-5 text-indigo-400" />
          </div>
          <div className="flex items-baseline justify-between">
            <span className="text-2xl font-black text-main">{stats?.totalEmpresasRegistradas || 0}</span>
            <span className="text-xs font-bold text-emerald-400 bg-emerald-500/10 px-2 py-0.5 rounded-md">
              {stats?.empresasActivas || 0} Activas
            </span>
          </div>
          <p className="text-[11px] text-muted">Instituciones financieras y mutuales registradas</p>
        </div>

        <div className="bg-surface border border-border p-5 rounded-2xl shadow-sm space-y-2">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold text-muted uppercase tracking-wider">Volumen Total Red</span>
            <TrendingUp className="w-5 h-5 text-emerald-400" />
          </div>
          <div className="flex items-baseline justify-between">
            <span className="text-2xl font-black text-emerald-400 font-mono">
              {formatCurrency(stats?.volumenColocadoTotalRed || 0)}
            </span>
          </div>
          <p className="text-[11px] text-muted">{stats?.totalCreditosProcesadosRed || 0} créditos emitidos globalmente</p>
        </div>

        <div className="bg-surface border border-border p-5 rounded-2xl shadow-sm space-y-2">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold text-muted uppercase tracking-wider">Facturación MRR SaaS</span>
            <DollarSign className="w-5 h-5 text-amber-400" />
          </div>
          <div className="flex items-baseline justify-between">
            <span className="text-2xl font-black text-amber-400 font-mono">
              {formatCurrency(stats?.recaudacionTotalMensualSaaS || 0)}
            </span>
            <span className="text-xs font-bold text-amber-400 bg-amber-500/10 px-2 py-0.5 rounded-md">
              Mensual
            </span>
          </div>
          <p className="text-[11px] text-muted">Ingresos recurrentes por suscripciones activas</p>
        </div>

        <div className="bg-surface border border-border p-5 rounded-2xl shadow-sm space-y-2">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold text-muted uppercase tracking-wider">Cobradores Conectados</span>
            <Users className="w-5 h-5 text-blue-400" />
          </div>
          <div className="flex items-baseline justify-between">
            <span className="text-2xl font-black text-blue-400">{stats?.totalUsuariosCobradoresRed || 0}</span>
            <span className="text-xs font-bold text-blue-400 bg-blue-500/10 px-2 py-0.5 rounded-md">
              En Calle
            </span>
          </div>
          <p className="text-[11px] text-muted">Agentes de cobranza operando en vivo con GPS</p>
        </div>
      </div>

      {/* Filter & Search Bar */}
      <div className="bg-surface border border-border rounded-2xl p-4 flex flex-col md:flex-row items-center justify-between gap-3 shadow-sm">
        <div className="relative w-full md:w-80">
          <Search className="absolute left-3 top-2.5 w-4 h-4 text-muted" />
          <input
            type="text"
            placeholder="Buscar por empresa, admin, email..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            className="w-full pl-9 pr-4 py-2 bg-surfaceHighlight border border-border rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-primary-500"
          />
        </div>

        <div className="flex items-center gap-2 w-full md:w-auto flex-wrap">
          <div className="flex items-center gap-1.5 bg-surfaceHighlight border border-border px-3 py-1.5 rounded-xl">
            <Filter className="w-3.5 h-3.5 text-muted" />
            <select
              value={filterPlan}
              onChange={(e) => setFilterPlan(e.target.value)}
              className="bg-transparent text-xs font-semibold text-main focus:outline-none cursor-pointer"
            >
              <option value="Todos" className="bg-surface">Todos los Planes</option>
              <option value="Enterprise" className="bg-surface">Enterprise</option>
              <option value="Pro" className="bg-surface">Pro</option>
              <option value="Basico" className="bg-surface">Básico</option>
            </select>
          </div>

          <div className="flex items-center gap-1.5 bg-surfaceHighlight border border-border px-3 py-1.5 rounded-xl">
            <select
              value={filterEstado}
              onChange={(e) => setFilterEstado(e.target.value)}
              className="bg-transparent text-xs font-semibold text-main focus:outline-none cursor-pointer"
            >
              <option value="Todos" className="bg-surface">Todos los Estados</option>
              <option value="Activo" className="bg-surface">Activos</option>
              <option value="Suspendido" className="bg-surface">Suspendidos</option>
            </select>
          </div>
        </div>
      </div>

      {/* Tenants Table */}
      <div className="bg-surface border border-border rounded-2xl overflow-hidden shadow-sm">
        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="border-b border-border bg-surfaceHighlight/30 text-xs font-bold text-muted uppercase tracking-wider">
                <th className="py-3.5 px-4">Empresa / Inquilino</th>
                <th className="py-3.5 px-4">Administrador</th>
                <th className="py-3.5 px-4">Plan SaaS</th>
                <th className="py-3.5 px-4 text-right">Créditos Activos</th>
                <th className="py-3.5 px-4 text-right">Capital en Calle</th>
                <th className="py-3.5 px-4 text-center">Cobradores</th>
                <th className="py-3.5 px-4 text-center">Estado</th>
                <th className="py-3.5 px-4 text-center">Acciones</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border text-sm">
              {filteredTenants.length === 0 ? (
                <tr>
                  <td colSpan={8} className="py-10 text-center text-muted">
                    No se encontraron empresas con los filtros especificados.
                  </td>
                </tr>
              ) : (
                filteredTenants.map((t) => (
                  <tr key={t.idEmpresa} className="hover:bg-surfaceHighlight/40 transition-colors">
                    <td className="py-3.5 px-4">
                      <div className="font-bold text-main flex items-center gap-2">
                        <span>{t.nombreEmpresa}</span>
                        <span className="text-[10px] font-mono px-1.5 py-0.5 bg-surfaceHighlight rounded text-muted">
                          #{t.idEmpresa}
                        </span>
                      </div>
                      <span className="text-xs text-muted block mt-0.5">@{t.usuario}</span>
                    </td>

                    <td className="py-3.5 px-4">
                      <div className="text-xs font-medium text-main">{t.administradorNombre}</div>
                      <div className="text-[11px] text-muted flex items-center gap-1 mt-0.5">
                        <Mail className="w-3 h-3" />
                        <span>{t.administradorEmail || '-'}</span>
                      </div>
                    </td>

                    <td className="py-3.5 px-4">
                      <span className={`inline-flex items-center gap-1 px-2.5 py-1 rounded-full text-xs font-bold ${
                        t.planSuscripcion === 'Enterprise'
                          ? 'bg-purple-500/10 text-purple-400 border border-purple-500/20'
                          : t.planSuscripcion === 'Pro'
                          ? 'bg-blue-500/10 text-blue-400 border border-blue-500/20'
                          : 'bg-slate-500/10 text-slate-400 border border-slate-500/20'
                      }`}>
                        <Sparkles className="w-3 h-3" />
                        {t.planSuscripcion}
                      </span>
                    </td>

                    <td className="py-3.5 px-4 text-right font-mono font-bold text-main">
                      {t.totalCreditosActivos}
                    </td>

                    <td className="py-3.5 px-4 text-right font-mono font-bold text-emerald-400">
                      {formatCurrency(t.saldoEnCalleActivo)}
                    </td>

                    <td className="py-3.5 px-4 text-center font-bold text-blue-400">
                      {t.totalCobradoresActivos}
                    </td>

                    <td className="py-3.5 px-4 text-center">
                      <span className={`inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-[11px] font-bold ${
                        t.esActivo
                          ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20'
                          : 'bg-rose-500/10 text-rose-400 border border-rose-500/20'
                      }`}>
                        {t.esActivo ? <CheckCircle2 className="w-3 h-3" /> : <XCircle className="w-3 h-3" />}
                        {t.esActivo ? 'Activo' : 'Suspendido'}
                      </span>
                    </td>

                    <td className="py-3.5 px-4 text-center">
                      <div className="flex items-center justify-center gap-1.5">
                        <button
                          onClick={() => handleOpenPlanModal(t)}
                          title="Gestionar Plan y Licencia"
                          className="p-1.5 text-muted hover:text-primary-400 hover:bg-surfaceHighlight rounded-lg transition"
                        >
                          <Edit className="w-4 h-4" />
                        </button>
                        <button
                          onClick={() => handleOpenBrandingModal(t)}
                          title="Configurar Marca Blanca"
                          className="p-1.5 text-muted hover:text-indigo-400 hover:bg-surfaceHighlight rounded-lg transition"
                        >
                          <Palette className="w-4 h-4" />
                        </button>
                        <button
                          onClick={() => toggleStatusMutation.mutate(t.idEmpresa)}
                          title={t.esActivo ? "Suspender Empresa" : "Reactivar Empresa"}
                          className={`p-1.5 rounded-lg transition ${
                            t.esActivo ? 'text-muted hover:text-rose-400 hover:bg-rose-500/10' : 'text-muted hover:text-emerald-400 hover:bg-emerald-500/10'
                          }`}
                        >
                          {t.esActivo ? <XCircle className="w-4 h-4" /> : <CheckCircle2 className="w-4 h-4" />}
                        </button>
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* Plan Management Modal */}
      {selectedTenantForPlan && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/70 backdrop-blur-sm animate-fadeIn">
          <div className="bg-surface border border-border rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-4">
            <div className="flex justify-between items-center border-b border-border pb-3">
              <div>
                <h3 className="text-lg font-bold text-main">Gestionar Suscripción SaaS</h3>
                <p className="text-xs text-muted">{selectedTenantForPlan.nombreEmpresa}</p>
              </div>
              <button onClick={() => setSelectedTenantForPlan(null)} className="text-muted hover:text-main">
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="space-y-3 text-sm">
              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">Plan de Suscripción</label>
                <select
                  value={planForm.planSuscripcion}
                  onChange={(e) => setPlanForm({ ...planForm, planSuscripcion: e.target.value })}
                  className="w-full p-2.5 bg-surfaceHighlight border border-border rounded-xl font-semibold text-main focus:ring-2 focus:ring-primary-500"
                >
                  <option value="Basico">Básico (Hasta 200 créditos)</option>
                  <option value="Pro">Profesional (Hasta 1,500 créditos)</option>
                  <option value="Enterprise">Enterprise Cloud (Ilimitado / 5,000 créditos)</option>
                </select>
              </div>

              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">Estado de la Licencia</label>
                <select
                  value={planForm.estadoSuscripcion}
                  onChange={(e) => setPlanForm({ ...planForm, estadoSuscripcion: e.target.value })}
                  className="w-full p-2.5 bg-surfaceHighlight border border-border rounded-xl font-semibold text-main focus:ring-2 focus:ring-primary-500"
                >
                  <option value="Activo">Activo (Acceso Completo)</option>
                  <option value="Prueba">Período de Prueba (Trial 14 días)</option>
                  <option value="Suspendido">Suspendido por Falta de Pago</option>
                  <option value="Vencido">Vencido</option>
                </select>
              </div>

              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">Tope de Créditos Activos (0 = según plan)</label>
                <input
                  type="number"
                  min={0}
                  value={planForm.limiteCreditosActivos}
                  onChange={(e) => setPlanForm({ ...planForm, limiteCreditosActivos: parseInt(e.target.value) || 0 })}
                  className="w-full p-2.5 bg-surfaceHighlight border border-border rounded-xl font-semibold text-main focus:ring-2 focus:ring-primary-500"
                />
                <p className="text-[11px] text-muted mt-1">Sólo puede reducir el límite del plan, nunca ampliarlo.</p>
              </div>

              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">Límite de Efectivo en Mano por Cobrador ($, 0 = sin límite)</label>
                <input
                  type="number"
                  value={planForm.limiteEfectivoCobrador}
                  onChange={(e) => setPlanForm({ ...planForm, limiteEfectivoCobrador: parseFloat(e.target.value) || 0 })}
                  className="w-full p-2.5 bg-surfaceHighlight border border-border rounded-xl font-semibold text-main focus:ring-2 focus:ring-primary-500"
                />
              </div>
            </div>

            <div className="flex gap-3 pt-2">
              <button
                type="button"
                onClick={() => setSelectedTenantForPlan(null)}
                className="flex-1 py-2.5 border border-border rounded-xl text-sm font-medium hover:bg-surfaceHighlight text-main"
              >
                Cancelar
              </button>
              <button
                type="button"
                disabled={planMutation.isPending}
                onClick={() => planMutation.mutate(planForm)}
                className="flex-1 py-2.5 bg-primary-600 hover:bg-primary-700 text-white rounded-xl text-sm font-bold shadow-lg shadow-primary-600/30 flex items-center justify-center gap-2"
              >
                {planMutation.isPending ? <Loader2 className="w-4 h-4 animate-spin" /> : 'Guardar Cambios'}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* White-Label Branding Modal */}
      {selectedTenantForBranding && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/70 backdrop-blur-sm animate-fadeIn">
          <div className="bg-surface border border-border rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-4">
            <div className="flex justify-between items-center border-b border-border pb-3">
              <div>
                <h3 className="text-lg font-bold text-main">Personalización Marca Blanca</h3>
                <p className="text-xs text-muted">{selectedTenantForBranding.nombreEmpresa}</p>
              </div>
              <button onClick={() => setSelectedTenantForBranding(null)} className="text-muted hover:text-main">
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="space-y-3 text-sm">
              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">Nombre Comercial de la Empresa</label>
                <input
                  type="text"
                  value={brandingForm.nombreFantasia}
                  onChange={(e) => setBrandingForm({ ...brandingForm, nombreFantasia: e.target.value })}
                  placeholder="Ej: CrediFast Mutual"
                  className="w-full p-2.5 bg-surfaceHighlight border border-border rounded-xl font-semibold text-main focus:ring-2 focus:ring-indigo-500"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">URL del Logotipo Institucional</label>
                <input
                  type="text"
                  value={brandingForm.logoUrl}
                  onChange={(e) => setBrandingForm({ ...brandingForm, logoUrl: e.target.value })}
                  placeholder="https://ejemplo.com/logo.png"
                  className="w-full p-2.5 bg-surfaceHighlight border border-border rounded-xl text-xs font-mono text-main focus:ring-2 focus:ring-indigo-500"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">Color de Marca Primario</label>
                <div className="flex items-center gap-3">
                  <input
                    type="color"
                    value={brandingForm.colorPrimario}
                    onChange={(e) => setBrandingForm({ ...brandingForm, colorPrimario: e.target.value })}
                    className="w-10 h-10 rounded-xl cursor-pointer bg-transparent border-0"
                  />
                  <span className="font-mono text-xs font-bold text-main">{brandingForm.colorPrimario}</span>
                </div>
              </div>
            </div>

            <div className="flex gap-3 pt-2">
              <button
                type="button"
                onClick={() => setSelectedTenantForBranding(null)}
                className="flex-1 py-2.5 border border-border rounded-xl text-sm font-medium hover:bg-surfaceHighlight text-main"
              >
                Cancelar
              </button>
              <button
                type="button"
                disabled={brandingMutation.isPending}
                onClick={() => brandingMutation.mutate({ id: selectedTenantForBranding.idEmpresa, dto: brandingForm })}
                className="flex-1 py-2.5 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl text-sm font-bold shadow-lg shadow-indigo-600/30 flex items-center justify-center gap-2"
              >
                {brandingMutation.isPending ? <Loader2 className="w-4 h-4 animate-spin" /> : 'Aplicar Marca Blanca'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
