import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { 
  getResumenCaja, 
  getMovimientosCaja, 
  crearMovimientoCaja, 
  eliminarMovimientoCaja, 
  transferirCajas,
  ejecutarCierreCaja,
  getHistorialCierres,
  getRendicionCobradores
} from '../services/cajaService';
import { 
  Wallet, 
  ArrowUpRight, 
  ArrowDownLeft, 
  Plus, 
  Download, 
  FileSpreadsheet, 
  Trash2, 
  Building2, 
  RefreshCw,
  Filter,
  ArrowLeftRight,
  Layers,
  Smartphone,
  ShieldCheck,
  FileText,
  Lock,
  Users,
  X
} from 'lucide-react';
import { formatCurrency, formatDate } from '../utils/formatters';
import { exportToPDF } from '../utils/pdfGenerator';
import { exportToExcel } from '../utils/excelGenerator';
import { ConfirmationModal } from '../components/ui/ConfirmationModal';
import { useToast } from '../context/ToastContext';
import { NuevoMovimientoCajaDTO, TransferenciaCajasDTO, RendicionCobradorDTO } from '../types';
import { ActaEntregaModal } from '../components/caja/ActaEntregaModal';
import { getErrorMessage } from '../utils/apiError';

const fechaLocalISO = () => {
  const ahora = new Date();
  return new Date(ahora.getTime() - ahora.getTimezoneOffset() * 60000).toISOString().split('T')[0];
};

export function CashManagement() {
  const queryClient = useQueryClient();
  const { addToast } = useToast();

  const [selectedDate, setSelectedDate] = useState<string>(fechaLocalISO());
  const [filterTipo, setFilterTipo] = useState<string>('Todos');
  const [activeTab, setActiveTab] = useState<'movimientos' | 'cierres' | 'rendicion'>('movimientos');
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [isArqueoOpen, setIsArqueoOpen] = useState(false);
  const [isTransferModalOpen, setIsTransferModalOpen] = useState(false);
  const [deleteConfirm, setDeleteConfirm] = useState<{ isOpen: boolean; id?: number }>({ isOpen: false });
  const [selectedRendicionForActa, setSelectedRendicionForActa] = useState<RendicionCobradorDTO | null>(null);

  // Form State
  const [formData, setFormData] = useState<NuevoMovimientoCajaDTO>({
    tipo: 'Egreso',
    concepto: '',
    monto: 0,
    medioPago: 'Efectivo',
    observaciones: ''
  });

  // Transfer State
  const [transferData, setTransferData] = useState<TransferenciaCajasDTO>({
    cuentaOrigen: 'Efectivo',
    cuentaDestino: 'Banco',
    monto: 0,
    observaciones: ''
  });

  // Arqueo State
  const [efectivoContado, setEfectivoContado] = useState<number>(0);
  const [observacionesArqueo, setObservacionesArqueo] = useState<string>('');
  const [isBlindCount, setIsBlindCount] = useState<boolean>(true);

  // Queries
  const { data: resumen, isLoading: isLoadingResumen, refetch: refetchResumen } = useQuery({
    queryKey: ['resumenCaja', selectedDate],
    queryFn: () => getResumenCaja(selectedDate)
  });

  const { data: movimientos, isLoading: isLoadingMovimientos } = useQuery({
    queryKey: ['movimientosCaja', selectedDate, filterTipo],
    queryFn: () => getMovimientosCaja(selectedDate, selectedDate, filterTipo)
  });

  const { data: cierres, isLoading: isLoadingCierres } = useQuery({
    queryKey: ['historialCierresCaja'],
    queryFn: getHistorialCierres
  });

  const { data: rendicionEquipo, isLoading: isLoadingRendicion } = useQuery({
    queryKey: ['rendicionCobradores', selectedDate],
    queryFn: () => getRendicionCobradores(selectedDate),
    enabled: activeTab === 'rendicion'
  });


  // Mutations
  const createMutation = useMutation({
    mutationFn: crearMovimientoCaja,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['resumenCaja'] });
      queryClient.invalidateQueries({ queryKey: ['movimientosCaja'] });
      addToast('Movimiento registrado en caja correctamente', 'success');
      setIsModalOpen(false);
      setFormData({ tipo: 'Egreso', concepto: '', monto: 0, medioPago: 'Efectivo', observaciones: '' });
    },
    onError: (err) => {
      addToast(getErrorMessage(err, 'Error al registrar el movimiento'), 'error');
    }
  });

  const transferMutation = useMutation({
    mutationFn: transferirCajas,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['resumenCaja'] });
      queryClient.invalidateQueries({ queryKey: ['movimientosCaja'] });
      addToast('Transferencia interna realizada exitosamente', 'success');
      setIsTransferModalOpen(false);
      setTransferData({ cuentaOrigen: 'Efectivo', cuentaDestino: 'Banco', monto: 0, observaciones: '' });
    },
    onError: (err) => {
      addToast(getErrorMessage(err, 'Error al realizar la transferencia'), 'error');
    }
  });

  const cierreMutation = useMutation({
    mutationFn: ejecutarCierreCaja,
    onSuccess: (cierreData) => {
      queryClient.invalidateQueries({ queryKey: ['resumenCaja'] });
      queryClient.invalidateQueries({ queryKey: ['historialCierresCaja'] });
      addToast('Cierre formal de turno ejecutado y bloqueado exitosamente', 'success');
      setIsArqueoOpen(false);
      
      // Generar Acta de Cierre en PDF
      const headers = ['Concepto', 'Monto'];
      const data = [
        ['Fecha de Cierre', formatDate(cierreData.fechaCierre)],
        ['Saldo Inicial de Caja', formatCurrency(cierreData.saldoInicial)],
        ['Total Ingresos del Turno', `+${formatCurrency(cierreData.totalIngresos)}`],
        ['Total Egresos del Turno', `-${formatCurrency(cierreData.totalEgresos)}`],
        ['Saldo Teórico en Sistema', formatCurrency(cierreData.saldoTeoricoSistema)],
        ['Saldo Físico Contado Declarado', formatCurrency(cierreData.saldoFisicoDeclarado)],
        ['Diferencia (Sobrante / Faltante)', formatCurrency(cierreData.diferencia)],
        ['Estado del Turno', cierreData.estado],
        ['Observaciones', cierreData.observaciones || 'Sin observaciones']
      ];
      exportToPDF(`Acta Oficial de Cierre de Caja #${cierreData.idCierre}`, headers, data, `Acta_Cierre_Caja_${cierreData.idCierre}`);
    },
    onError: (err) => {
      addToast(getErrorMessage(err, 'No se pudo realizar el cierre de caja'), 'error');
    }
  });

  const deleteMutation = useMutation({
    mutationFn: eliminarMovimientoCaja,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['resumenCaja'] });
      queryClient.invalidateQueries({ queryKey: ['movimientosCaja'] });
      addToast('Movimiento eliminado', 'success');
      setDeleteConfirm({ isOpen: false });
    },
    onError: (err) => {
      addToast(getErrorMessage(err, 'No se pudo eliminar el movimiento'), 'error');
    }
  });

  const handleExportPDF = () => {
    if (!movimientos || movimientos.length === 0) return;

    const headers = ['ID', 'Fecha', 'Tipo', 'Concepto', 'Medio', 'Monto'];
    const data = movimientos.map(m => [
      `#${m.idMovimiento}`,
      formatDate(m.fecha),
      m.tipo,
      m.concepto,
      m.medioPago || 'Efectivo',
      `${m.tipo === 'Ingreso' ? '+' : '-'}${formatCurrency(m.monto)}`
    ]);

    exportToPDF('Reporte de Movimientos de Caja y Tesorería', headers, data, 'caja_movimientos');
  };

  const handleExportExcel = () => {
    if (!movimientos || movimientos.length === 0) return;

    const data = movimientos.map(m => ({
      ID: m.idMovimiento,
      Fecha: formatDate(m.fecha),
      Tipo: m.tipo,
      Concepto: m.concepto,
      'Medio de Pago': m.medioPago || 'Efectivo',
      Monto: m.monto,
      Observaciones: m.observaciones || ''
    }));

    exportToExcel(data, 'Movimientos_Caja', 'Caja');
  };

  const diferenciaArqueo = efectivoContado - (resumen?.saldoEfectivo || 0);

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-main flex items-center gap-2">
            <Wallet className="h-7 w-7 text-primary-500" />
            Caja y Tesorería Institucional
          </h1>
          <p className="text-muted text-sm mt-1">
            Arqueo ciego en vivo, control patrimonial multi-cuenta, egresos por desembolso e ingresos por cobranza.
          </p>
        </div>

        <div className="flex items-center gap-2 flex-wrap">
          <input
            type="date"
            value={selectedDate}
            max={fechaLocalISO()}
            onChange={(e) => e.target.value && setSelectedDate(e.target.value)}
            className="px-3 py-2 bg-surfaceHighlight border border-border rounded-lg text-main text-sm focus:outline-none focus:border-primary-500"
            title="Fecha de caja a consultar"
            aria-label="Fecha de caja a consultar"
          />
          <button
            onClick={() => { refetchResumen(); }}
            className="flex items-center gap-1.5 px-3 py-2 bg-surfaceHighlight hover:bg-border text-main rounded-lg border border-border transition-colors text-sm font-medium"
            title="Actualizar saldos"
          >
            <RefreshCw className="h-4 w-4" />
            <span>Actualizar</span>
          </button>
          <button
            onClick={() => setIsTransferModalOpen(true)}
            className="flex items-center gap-1.5 px-3.5 py-2 bg-blue-500/10 hover:bg-blue-500/20 text-blue-400 border border-blue-500/30 rounded-lg transition-colors text-sm font-medium"
            title="Transferir fondos entre Efectivo, Bancos y Billeteras"
          >
            <ArrowLeftRight className="h-4 w-4" />
            <span>Transferencia Interna</span>
          </button>
          <button
            onClick={() => setIsArqueoOpen(true)}
            className="flex items-center gap-1.5 px-3.5 py-2 bg-amber-500/10 hover:bg-amber-500/20 text-amber-400 border border-amber-500/30 rounded-lg transition-colors text-sm font-bold shadow-sm"
          >
            <Lock className="h-4 w-4" />
            <span>Arqueo y Cierre de Turno</span>
          </button>
          <button
            onClick={() => setIsModalOpen(true)}
            className="flex items-center gap-2 px-4 py-2 bg-primary-600 hover:bg-primary-700 text-white rounded-lg transition-colors font-medium shadow-md shadow-primary-600/20 text-sm"
          >
            <Plus className="h-4 w-4" />
            <span>Nuevo Movimiento</span>
          </button>
        </div>
      </div>

      {/* Multi-Account Breakdown Banner */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {/* Total Consolidado */}
        <div className="bg-gradient-to-br from-surface to-surfaceHighlight border border-primary-500/30 rounded-2xl p-5 shadow-lg">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold text-primary-400 uppercase tracking-wider">Saldo Consolidado</span>
            <div className="p-2.5 bg-primary-500/10 text-primary-400 rounded-xl">
              <Layers className="h-5 w-5" />
            </div>
          </div>
          <div className="mt-3">
            <span className="text-2xl font-black text-main">
              {isLoadingResumen ? '...' : formatCurrency(resumen?.saldoTotal || 0)}
            </span>
          </div>
          <div className="mt-2 text-[11px] text-muted">
            Patrimonio líquido total de tesorería
          </div>
        </div>

        {/* Efectivo en Mano */}
        <div className="bg-surface border border-border rounded-2xl p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold text-muted uppercase tracking-wider">Caja Efectivo</span>
            <div className="p-2.5 bg-emerald-500/10 text-emerald-400 rounded-xl">
              <Wallet className="h-5 w-5" />
            </div>
          </div>
          <div className="mt-3">
            <span className="text-2xl font-black text-emerald-400">
              {isLoadingResumen ? '...' : formatCurrency(resumen?.saldoEfectivo || 0)}
            </span>
          </div>
          <div className="mt-2 text-[11px] text-muted">
            Billetes físicos para préstamos de mostrador
          </div>
        </div>

        {/* Cuentas Bancarias */}
        <div className="bg-surface border border-border rounded-2xl p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold text-muted uppercase tracking-wider">Cuentas Bancarias</span>
            <div className="p-2.5 bg-blue-500/10 text-blue-400 rounded-xl">
              <Building2 className="h-5 w-5" />
            </div>
          </div>
          <div className="mt-3">
            <span className="text-2xl font-black text-blue-400">
              {isLoadingResumen ? '...' : formatCurrency(resumen?.saldoBancos || 0)}
            </span>
          </div>
          <div className="mt-2 text-[11px] text-muted">
            Fondos bancarios (Caja de Ahorro / Cta Cte)
          </div>
        </div>

        {/* Billeteras Virtuales */}
        <div className="bg-surface border border-border rounded-2xl p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold text-muted uppercase tracking-wider">Billeteras Virtuales</span>
            <div className="p-2.5 bg-purple-500/10 text-purple-400 rounded-xl">
              <Smartphone className="h-5 w-5" />
            </div>
          </div>
          <div className="mt-3">
            <span className="text-2xl font-black text-purple-400">
              {isLoadingResumen ? '...' : formatCurrency(resumen?.saldoBilleteras || 0)}
            </span>
          </div>
          <div className="mt-2 text-[11px] text-muted">
            Mercado Pago, Ualá y cobros QR
          </div>
        </div>
      </div>

      {/* Tabs Selector */}
      <div className="flex items-center gap-2 border-b border-border pb-2">
        <button
          onClick={() => setActiveTab('movimientos')}
          className={`px-4 py-2 rounded-lg text-sm font-bold transition-colors ${
            activeTab === 'movimientos'
              ? 'bg-primary-500/10 text-primary-500 border border-primary-500/30'
              : 'text-muted hover:text-main'
          }`}
        >
          Libro Diario de Movimientos
        </button>
        <button
          onClick={() => setActiveTab('cierres')}
          className={`px-4 py-2 rounded-lg text-sm font-bold transition-colors ${
            activeTab === 'cierres'
              ? 'bg-primary-500/10 text-primary-500 border border-primary-500/30'
              : 'text-muted hover:text-main'
          }`}
        >
          Historial de Cierres de Turno
        </button>
        <button
          onClick={() => setActiveTab('rendicion')}
          className={`flex items-center gap-1.5 px-4 py-2 rounded-lg text-sm font-bold transition-colors ${
            activeTab === 'rendicion'
              ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/30'
              : 'text-muted hover:text-main'
          }`}
        >
          <Users className="h-4 w-4 text-emerald-400" />
          <span>Rendición de Cobradores</span>
        </button>
      </div>


      {activeTab === 'movimientos' && (
        /* Movements Section */
        <div className="bg-surface border border-border rounded-xl overflow-hidden shadow-sm">
          {/* Controls Bar */}
          <div className="p-4 border-b border-border flex flex-col sm:flex-row sm:items-center justify-between gap-3 bg-surfaceHighlight/30">
            <div className="flex items-center gap-3 flex-wrap">
              <div className="flex items-center gap-1.5 bg-surface border border-border rounded-lg px-3 py-1.5">
                <Filter className="h-4 w-4 text-muted" />
                <select
                  value={filterTipo}
                  onChange={(e) => setFilterTipo(e.target.value)}
                  aria-label="Filtrar por tipo de movimiento"
                  className="bg-transparent text-sm text-main font-medium focus:outline-none cursor-pointer"
                >
                  <option value="Todos" className="bg-surface text-main">Todos los movimientos</option>
                  <option value="Ingreso" className="bg-surface text-main">Solo Ingresos (+)</option>
                  <option value="Egreso" className="bg-surface text-main">Solo Egresos (-)</option>
                </select>
              </div>
            </div>

            <div className="flex items-center gap-2">
              <button
                onClick={handleExportPDF}
                className="flex items-center gap-1 px-3 py-1.5 text-xs bg-surface border border-border hover:bg-surfaceHighlight rounded-lg text-main transition-colors font-medium"
              >
                <Download className="h-3.5 w-3.5 text-rose-400" />
                <span>PDF</span>
              </button>
              <button
                onClick={handleExportExcel}
                className="flex items-center gap-1 px-3 py-1.5 text-xs bg-surface border border-border hover:bg-surfaceHighlight rounded-lg text-main transition-colors font-medium"
              >
                <FileSpreadsheet className="h-3.5 w-3.5 text-emerald-400" />
                <span>Excel</span>
              </button>
            </div>
          </div>

          {/* Table */}
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="border-b border-border bg-surfaceHighlight/20 text-xs font-semibold text-muted uppercase">
                  <th className="py-3 px-4">Fecha</th>
                  <th className="py-3 px-4">Tipo</th>
                  <th className="py-3 px-4">Concepto</th>
                  <th className="py-3 px-4">Cuenta / Medio</th>
                  <th className="py-3 px-4 text-right">Monto</th>
                  <th className="py-3 px-4 text-center">Acciones</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border text-sm">
                {isLoadingMovimientos ? (
                  <tr>
                    <td colSpan={6} className="py-8 text-center text-muted">
                      Cargando movimientos de tesorería...
                    </td>
                  </tr>
                ) : !movimientos || movimientos.length === 0 ? (
                  <tr>
                    <td colSpan={6} className="py-8 text-center text-muted">
                      No hay movimientos registrados en este período.
                    </td>
                  </tr>
                ) : (
                  movimientos.map((m) => (
                    <tr key={m.idMovimiento} className="hover:bg-surfaceHighlight/40 transition-colors">
                      <td className="py-3 px-4 text-muted text-xs font-mono">
                        {formatDate(m.fecha)}
                      </td>
                      <td className="py-3 px-4">
                        <span className={`inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full text-xs font-semibold ${
                          m.tipo === 'Ingreso' 
                            ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20' 
                            : 'bg-rose-500/10 text-rose-400 border border-rose-500/20'
                        }`}>
                          {m.tipo === 'Ingreso' ? <ArrowDownLeft className="h-3 w-3" /> : <ArrowUpRight className="h-3 w-3" />}
                          {m.tipo}
                        </span>
                      </td>
                      <td className="py-3 px-4 text-main font-medium">
                        {m.concepto}
                        {m.observaciones && (
                          <p className="text-xs text-muted font-normal mt-0.5">{m.observaciones}</p>
                        )}
                      </td>
                      <td className="py-3 px-4 text-muted text-xs">
                        <span className="bg-surfaceHighlight border border-border px-2 py-0.5 rounded">
                          {m.medioPago || 'Efectivo'}
                        </span>
                      </td>
                      <td className={`py-3 px-4 text-right font-mono font-bold ${
                        m.tipo === 'Ingreso' ? 'text-emerald-400' : 'text-rose-400'
                      }`}>
                        {m.tipo === 'Ingreso' ? '+' : '-'}{formatCurrency(m.monto)}
                      </td>
                      <td className="py-3 px-4 text-center">
                        {!m.idPago && !m.idPrestamo && (
                          <button
                            onClick={() => setDeleteConfirm({ isOpen: true, id: m.idMovimiento })}
                            className="p-1.5 text-muted hover:text-rose-400 hover:bg-rose-500/10 rounded-lg transition-colors"
                            title="Eliminar movimiento manual"
                          >
                            <Trash2 className="h-4 w-4" />
                          </button>
                        )}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {activeTab === 'cierres' && (
        /* Closures History Tab */
        <div className="bg-surface border border-border rounded-xl overflow-hidden shadow-sm">
          <div className="p-4 border-b border-border bg-surfaceHighlight/30 flex items-center justify-between">
            <div>
              <h2 className="text-sm font-bold text-main">Actas de Cierre Diario y Arqueo Ciego</h2>
              <p className="text-xs text-muted">Auditoría inmutable de turnos de caja con diferencias declaradas</p>
            </div>
            <div className="flex items-center gap-2">
              <ShieldCheck className="h-5 w-5 text-emerald-400" />
            </div>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="border-b border-border bg-surfaceHighlight/20 text-xs font-semibold text-muted uppercase">
                  <th className="py-3 px-4">Acta Nº</th>
                  <th className="py-3 px-4">Fecha Turno</th>
                  <th className="py-3 px-4 text-right">Saldo Inicial</th>
                  <th className="py-3 px-4 text-right">Ingresos</th>
                  <th className="py-3 px-4 text-right">Egresos</th>
                  <th className="py-3 px-4 text-right">Saldo Teórico</th>
                  <th className="py-3 px-4 text-right">Físico Contado</th>
                  <th className="py-3 px-4 text-right">Diferencia</th>
                  <th className="py-3 px-4 text-center">Estado</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border text-sm font-mono">
                {isLoadingCierres ? (
                  <tr>
                    <td colSpan={9} className="py-8 text-center text-muted font-sans">
                      Cargando historial de cierres...
                    </td>
                  </tr>
                ) : !cierres || cierres.length === 0 ? (
                  <tr>
                    <td colSpan={9} className="py-8 text-center text-muted font-sans">
                      No hay actas de cierre registradas aún.
                    </td>
                  </tr>
                ) : (
                  cierres.map((c) => (
                    <tr key={c.idCierre} className="hover:bg-surfaceHighlight/40 transition-colors">
                      <td className="py-3 px-4 font-bold text-primary-400">
                        #{c.idCierre.toString().padStart(4, '0')}
                      </td>
                      <td className="py-3 px-4 text-main">
                        {formatDate(c.fechaCierre)}
                      </td>
                      <td className="py-3 px-4 text-right text-muted">
                        {formatCurrency(c.saldoInicial)}
                      </td>
                      <td className="py-3 px-4 text-right text-emerald-400">
                        +{formatCurrency(c.totalIngresos)}
                      </td>
                      <td className="py-3 px-4 text-right text-rose-400">
                        -{formatCurrency(c.totalEgresos)}
                      </td>
                      <td className="py-3 px-4 text-right font-bold text-main">
                        {formatCurrency(c.saldoTeoricoSistema)}
                      </td>
                      <td className="py-3 px-4 text-right font-bold text-emerald-400">
                        {formatCurrency(c.saldoFisicoDeclarado)}
                      </td>
                      <td className={`py-3 px-4 text-right font-bold ${
                        Math.abs(c.diferencia) < 0.01
                          ? 'text-emerald-400'
                          : c.diferencia > 0
                          ? 'text-blue-400'
                          : 'text-rose-400'
                      }`}>
                        {formatCurrency(c.diferencia)}
                      </td>
                      <td className="py-3 px-4 text-center font-sans">
                        <span className="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full text-xs font-semibold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20">
                          <Lock className="h-3 w-3" />
                          {c.estado}
                        </span>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {activeTab === 'rendicion' && (
        /* Rendición de Cobradores Section */
        <div className="space-y-6">
          {/* Summary KPIs Rendicion */}
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div className="bg-surface border border-border rounded-2xl p-5 shadow-sm">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-muted uppercase tracking-wider">Recaudación Total Equipo</span>
                <div className="p-2.5 bg-emerald-500/10 text-emerald-400 rounded-xl">
                  <Wallet className="h-5 w-5" />
                </div>
              </div>
              <div className="mt-3">
                <span className="text-2xl font-black text-emerald-400">
                  {isLoadingRendicion ? '...' : formatCurrency(rendicionEquipo?.totalRecaudadoEquipo || 0)}
                </span>
              </div>
              <div className="mt-2 text-[11px] text-muted">
                Total cobrado por todo el equipo en la fecha {formatDate(selectedDate)}
              </div>
            </div>

            <div className="bg-surface border border-border rounded-2xl p-5 shadow-sm">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-muted uppercase tracking-wider">Operaciones de Cobro</span>
                <div className="p-2.5 bg-primary-500/10 text-primary-400 rounded-xl">
                  <FileText className="h-5 w-5" />
                </div>
              </div>
              <div className="mt-3">
                <span className="text-2xl font-black text-main">
                  {isLoadingRendicion ? '...' : rendicionEquipo?.totalOperacionesEquipo || 0}
                </span>
              </div>
              <div className="mt-2 text-[11px] text-muted">
                Recibos de cobro emitidos hoy en calle y sucursal
              </div>
            </div>

            <div className="bg-surface border border-border rounded-2xl p-5 shadow-sm">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-muted uppercase tracking-wider">Cobradores Activos</span>
                <div className="p-2.5 bg-blue-500/10 text-blue-400 rounded-xl">
                  <Users className="h-5 w-5" />
                </div>
              </div>
              <div className="mt-3">
                <span className="text-2xl font-black text-blue-400">
                  {isLoadingRendicion ? '...' : rendicionEquipo?.rendiciones.filter(r => r.cantidadCobros > 0).length || 0} / {rendicionEquipo?.rendiciones.length || 0}
                </span>
              </div>
              <div className="mt-2 text-[11px] text-muted">
                Personal con cobros registrados en la jornada
              </div>
            </div>
          </div>

          {/* Cards per Collector */}
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            {isLoadingRendicion ? (
              <div className="col-span-full py-12 text-center text-muted">
                Cargando rendición de cobradores del equipo...
              </div>
            ) : !rendicionEquipo?.rendiciones || rendicionEquipo.rendiciones.length === 0 ? (
              <div className="col-span-full py-12 text-center text-muted">
                No hay cobros registrados en la fecha seleccionada.
              </div>
            ) : (
              rendicionEquipo.rendiciones.map((r) => (
                <div key={r.idCobrador} className="bg-surface border border-border rounded-2xl p-5 shadow-sm space-y-4 hover:border-border/80 transition-all">
                  <div className="flex items-start justify-between">
                    <div>
                      <div className="flex items-center gap-2">
                        <h3 className="text-base font-bold text-main">{r.nombreCobrador}</h3>
                        <span className="text-[11px] px-2 py-0.5 rounded-full bg-surfaceHighlight border border-border text-muted">
                          {r.sucursal || 'Casa Central'}
                        </span>
                      </div>
                      <p className="text-xs text-muted mt-0.5">Usuario: @{r.usuario} • {r.cantidadCobros} cobros realizados</p>
                    </div>
                    <span className="text-xl font-black text-emerald-400 font-mono">
                      {formatCurrency(r.totalCobrado)}
                    </span>
                  </div>

                  <div className="grid grid-cols-2 gap-3 p-3 bg-surfaceHighlight/40 rounded-xl text-xs">
                    <div>
                      <span className="text-muted block">Efectivo a Entregar:</span>
                      <span className="font-bold text-emerald-400 font-mono text-sm">
                        {formatCurrency(r.totalEfectivo)}
                      </span>
                    </div>
                    <div>
                      <span className="text-muted block">Digital / Transferencias:</span>
                      <span className="font-bold text-blue-400 font-mono text-sm">
                        {formatCurrency(r.totalDigital)}
                      </span>
                    </div>
                  </div>

                  {r.cobrosDetalle && r.cobrosDetalle.length > 0 ? (
                    <div className="space-y-2 pt-2 border-t border-border">
                      <div className="flex justify-between items-center text-xs font-semibold text-muted">
                        <span>Detalle de Cobros ({r.cobrosDetalle.length})</span>
                      </div>
                      <div className="max-h-40 overflow-y-auto space-y-1.5 pr-1">
                        {r.cobrosDetalle.map((c) => (
                          <div key={c.idPago} className="flex justify-between items-center text-xs bg-surfaceHighlight/30 p-2 rounded-lg">
                            <div>
                              <span className="text-main font-medium">{c.nombreCliente || `Cliente #${c.dniCliente || '-'}`}</span>
                              <span className="text-[10px] text-muted block">Cuota #{c.nroCuota} • Recibo #{c.idPago}</span>
                            </div>
                            <span className="font-mono font-bold text-main">{formatCurrency(c.monto)}</span>
                          </div>
                        ))}
                      </div>
                    </div>
                  ) : (
                    <div className="text-xs text-muted text-center py-2 italic">
                      Sin cobros registrados en esta fecha.
                    </div>
                  )}

                  {r.totalCobrado > 0 && (
                    <button
                      onClick={() => setSelectedRendicionForActa(r)}
                      className="w-full mt-2 py-2.5 px-3 bg-emerald-600/10 hover:bg-emerald-600 text-emerald-400 hover:text-white border border-emerald-500/30 hover:border-emerald-600 font-bold rounded-xl text-xs flex items-center justify-center gap-2 transition shadow-sm"
                    >
                      <ShieldCheck className="h-4 w-4" />
                      <span>Traspasar a Bóveda & Emitir Acta Digital (SHA-256)</span>
                    </button>
                  )}
                </div>
              ))
            )}
          </div>
        </div>
      )}


      {/* Modal Acta Entrega Boveda */}
      {selectedRendicionForActa && (
        <ActaEntregaModal
          rendicion={selectedRendicionForActa}
          onClose={() => setSelectedRendicionForActa(null)}
          onSuccess={() => {
            queryClient.invalidateQueries({ queryKey: ['caja-resumen'] });
            queryClient.invalidateQueries({ queryKey: ['caja-movimientos'] });
            queryClient.invalidateQueries({ queryKey: ['rendicion-cobradores'] });
            addToast('Fondos traspasados a Bóveda y Acta emitida con éxito.', 'success');
          }}
        />
      )}

      {/* Modal Nuevo Movimiento Manual */}
      {isModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm animate-fade-in">
          <div className="bg-surface border border-border rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-5">
            <div className="flex items-center justify-between border-b border-border pb-4">
              <h2 className="text-lg font-bold text-main flex items-center gap-2">
                <Plus className="h-5 w-5 text-primary-500" />
                Registrar Movimiento en Caja
              </h2>
              <button
                onClick={() => setIsModalOpen(false)}
                className="p-1 hover:bg-surfaceHighlight rounded-lg text-muted hover:text-main"
              >
                <X className="h-5 w-5" />
              </button>
            </div>

            <form
              onSubmit={(e) => {
                e.preventDefault();
                createMutation.mutate(formData);
              }}
              className="space-y-4"
            >
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">
                    Tipo de Movimiento
                  </label>
                  <select
                    value={formData.tipo}
                    onChange={(e) => setFormData({ ...formData, tipo: e.target.value as 'Ingreso' | 'Egreso' })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs font-medium focus:outline-none focus:border-primary-500"
                  >
                    <option value="Egreso">Egreso (Gasto / Retiro)</option>
                    <option value="Ingreso">Ingreso (Aporte Capital)</option>
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">
                    Cuenta / Medio
                  </label>
                  <select
                    value={formData.medioPago}
                    onChange={(e) => setFormData({ ...formData, medioPago: e.target.value })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs font-medium focus:outline-none focus:border-primary-500"
                  >
                    <option value="Efectivo">Caja Efectivo</option>
                    <option value="Banco">Cuenta Bancaria</option>
                    <option value="Mercado Pago">Billetera Virtual</option>
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">
                  Categoría de Gasto Rápida
                </label>
                <div className="flex flex-wrap gap-1.5 mb-2">
                  {['Alquiler', 'Servicios', 'Sueldos', 'Viáticos', 'Publicidad', 'Insumos', 'Retiro Socio'].map((cat) => (
                    <button
                      type="button"
                      key={cat}
                      onClick={() => {
                        const current = formData.concepto.replace(/^\[.*?\]\s*/, '');
                        setFormData({
                          ...formData,
                          tipo: cat === 'Retiro Socio' ? 'Egreso' : formData.tipo,
                          concepto: `[${cat}] ${current}`.trim()
                        });
                      }}
                      className="px-2.5 py-1 rounded-lg text-[11px] font-semibold bg-surfaceHighlight hover:bg-primary-500/20 hover:text-primary-400 border border-border transition-all"
                    >
                      {cat}
                    </button>
                  ))}
                </div>

                <label className="block text-xs font-semibold text-muted uppercase mb-1">
                  Concepto / Motivo
                </label>
                <input
                  type="text"
                  required
                  placeholder="Ej. [Alquiler] Pago de alquiler de oficina central..."
                  value={formData.concepto}
                  onChange={(e) => setFormData({ ...formData, concepto: e.target.value })}
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-primary-500"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">
                  Monto ($)
                </label>
                <input
                  type="number"
                  step="0.01"
                  min="0.01"
                  required
                  value={formData.monto || ''}
                  onChange={(e) => setFormData({ ...formData, monto: parseFloat(e.target.value) || 0 })}
                  placeholder="0.00"
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main font-mono text-base font-bold focus:outline-none focus:border-primary-500"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">
                  Observaciones Adicionales (Opcional)
                </label>
                <input
                  type="text"
                  value={formData.observaciones || ''}
                  onChange={(e) => setFormData({ ...formData, observaciones: e.target.value })}
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs focus:outline-none focus:border-primary-500"
                />
              </div>

              <div className="flex items-center justify-end gap-3 pt-3 border-t border-border">
                <button
                  type="button"
                  onClick={() => setIsModalOpen(false)}
                  className="px-4 py-2 bg-surfaceHighlight hover:bg-border text-main rounded-lg text-xs font-medium transition-colors"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={createMutation.isPending}
                  className="px-4 py-2 bg-primary-600 hover:bg-primary-700 text-white rounded-lg text-xs font-bold transition-all shadow-md shadow-primary-600/20 disabled:opacity-50"
                >
                  {createMutation.isPending ? 'Guardando...' : 'Asentar Movimiento'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal Arqueo Ciego y Cierre de Turno */}
      {isArqueoOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm animate-fade-in">
          <div className="bg-surface border border-border rounded-2xl max-w-lg w-full p-6 shadow-2xl space-y-5">
            <div className="flex items-center justify-between border-b border-border pb-4">
              <div className="flex items-center gap-2.5">
                <div className="p-2 bg-amber-500/10 text-amber-400 rounded-xl border border-amber-500/20">
                  <Lock className="h-5 w-5" />
                </div>
                <div>
                  <h2 className="text-lg font-bold text-main">Arqueo Ciego y Cierre de Turno</h2>
                  <p className="text-xs text-muted">Declare el efectivo físico antes de emitir el acta formal</p>
                </div>
              </div>
              <button
                onClick={() => setIsArqueoOpen(false)}
                className="p-1 hover:bg-surfaceHighlight rounded-lg text-muted hover:text-main"
              >
                <X className="h-5 w-5" />
              </button>
            </div>

            <div className="space-y-4">
              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">
                  1. Dinero Físico Contado en Caja ($)
                </label>
                <input
                  type="number"
                  step="0.01"
                  min="0"
                  placeholder="Ingrese el importe exacto de billetes en caja"
                  value={efectivoContado || ''}
                  onChange={(e) => setEfectivoContado(parseFloat(e.target.value) || 0)}
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xl font-bold font-mono focus:outline-none focus:border-amber-500"
                />
                <div className="flex items-center justify-between mt-2">
                  <span className="text-xs text-muted">Modo Auditoría Ciega (Oculta saldo del sistema al cajero):</span>
                  <button
                    type="button"
                    onClick={() => setIsBlindCount(!isBlindCount)}
                    className={`px-2.5 py-0.5 rounded-full text-[11px] font-bold border transition-all ${
                      isBlindCount ? 'bg-amber-500/20 text-amber-300 border-amber-500/30' : 'bg-surfaceHighlight text-muted border-border'
                    }`}
                  >
                    {isBlindCount ? '🔒 Modo Ciego Activo' : '👁️ Saldo Revelado'}
                  </button>
                </div>
              </div>

              {/* Live Difference Display */}
              {(!isBlindCount || efectivoContado > 0) ? (
                <div className={`p-4 rounded-xl border flex items-center justify-between ${
                  Math.abs(diferenciaArqueo) < 0.01
                    ? 'bg-emerald-500/10 border-emerald-500/30 text-emerald-400'
                    : diferenciaArqueo > 0
                    ? 'bg-blue-500/10 border-blue-500/30 text-blue-400'
                    : 'bg-rose-500/10 border-rose-500/30 text-rose-400'
                }`}>
                  <div>
                    <div className="text-xs font-semibold uppercase">
                      {Math.abs(diferenciaArqueo) < 0.01 ? 'Caja Perfecta (Cuadrada)' : diferenciaArqueo > 0 ? 'Sobrante de Caja' : 'Faltante de Caja'}
                    </div>
                    <div className="text-xs opacity-80 mt-0.5">
                      Saldo Teórico Sistema: {formatCurrency(resumen?.saldoEfectivo || 0)}
                    </div>
                  </div>
                  <div className="text-xl font-bold font-mono">
                    {formatCurrency(diferenciaArqueo)}
                  </div>
                </div>
              ) : (
                <div className="p-4 rounded-xl border border-dashed border-border bg-surfaceHighlight/50 text-center text-xs text-muted">
                  🔒 El saldo teórico del sistema se encuentra oculto para garantizar un conteo ciego sin sesgos.
                </div>
              )}

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">
                  2. Observaciones del Cierre (Opcional)
                </label>
                <input
                  type="text"
                  placeholder="Ej. Faltante cubierto por cajero / Cierre turno tarde..."
                  value={observacionesArqueo}
                  onChange={(e) => setObservacionesArqueo(e.target.value)}
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs focus:outline-none focus:border-amber-500"
                />
              </div>

              <div className="flex items-center justify-end gap-3 pt-3 border-t border-border">
                <button
                  type="button"
                  onClick={() => setIsArqueoOpen(false)}
                  className="px-4 py-2 bg-surfaceHighlight hover:bg-border text-main rounded-lg text-xs font-medium transition-colors"
                >
                  Cancelar
                </button>
                <button
                  type="button"
                  disabled={cierreMutation.isPending}
                  onClick={() => {
                    cierreMutation.mutate({
                      saldoFisicoDeclarado: efectivoContado,
                      observaciones: observacionesArqueo,
                      fechaCierre: selectedDate
                    });
                  }}
                  className="px-5 py-2.5 bg-amber-600 hover:bg-amber-500 text-white rounded-lg text-xs font-bold transition-all shadow-md shadow-amber-600/20 flex items-center space-x-1.5 disabled:opacity-50"
                >
                  <Lock className="w-4 h-4" />
                  <span>{cierreMutation.isPending ? 'Emitiendo Acta...' : 'Confirmar Cierre y Bloquear'}</span>
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Modal Transferencia Interna */}
      {isTransferModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm animate-fade-in">
          <div className="bg-surface border border-border rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-5">
            <div className="flex items-center justify-between border-b border-border pb-4">
              <div className="flex items-center gap-3">
                <div className="p-2.5 bg-blue-500/10 text-blue-400 rounded-xl border border-blue-500/20">
                  <ArrowLeftRight className="h-5 w-5" />
                </div>
                <div>
                  <h2 className="text-lg font-bold text-main">Transferencia entre Cuentas</h2>
                  <p className="text-xs text-muted">Movimiento interno de fondos sin alterar el balance patrimonial</p>
                </div>
              </div>
              <button
                onClick={() => setIsTransferModalOpen(false)}
                className="p-1 hover:bg-surfaceHighlight rounded-lg text-muted hover:text-main"
              >
                <X className="h-5 w-5" />
              </button>
            </div>

            <form
              onSubmit={(e) => {
                e.preventDefault();
                if (transferData.cuentaOrigen === transferData.cuentaDestino) {
                  addToast('La cuenta origen y destino deben ser distintas', 'error');
                  return;
                }
                if (transferData.monto <= 0) {
                  addToast('Ingrese un monto válido a transferir', 'error');
                  return;
                }
                transferMutation.mutate(transferData);
              }}
              className="space-y-4"
            >
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">
                    Cuenta Origen (Sale)
                  </label>
                  <select
                    value={transferData.cuentaOrigen}
                    onChange={(e) => setTransferData({ ...transferData, cuentaOrigen: e.target.value })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs font-medium focus:outline-none focus:border-blue-500"
                  >
                    <option value="Efectivo">Caja Efectivo</option>
                    <option value="Banco">Cuenta Bancaria</option>
                    <option value="Mercado Pago">Billetera Virtual</option>
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">
                    Cuenta Destino (Entra)
                  </label>
                  <select
                    value={transferData.cuentaDestino}
                    onChange={(e) => setTransferData({ ...transferData, cuentaDestino: e.target.value })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs font-medium focus:outline-none focus:border-blue-500"
                  >
                    <option value="Banco">Cuenta Bancaria</option>
                    <option value="Efectivo">Caja Efectivo</option>
                    <option value="Mercado Pago">Billetera Virtual</option>
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">
                  Monto a Transferir ($)
                </label>
                <input
                  type="number"
                  step="0.01"
                  min="1"
                  required
                  value={transferData.monto || ''}
                  onChange={(e) => setTransferData({ ...transferData, monto: parseFloat(e.target.value) || 0 })}
                  placeholder="0.00"
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main font-mono text-base font-bold focus:outline-none focus:border-blue-500"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">
                  Motivo / Observaciones (Opcional)
                </label>
                <input
                  type="text"
                  placeholder="Ej. Extracción bancaria para reposición de caja chica"
                  value={transferData.observaciones || ''}
                  onChange={(e) => setTransferData({ ...transferData, observaciones: e.target.value })}
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs focus:outline-none focus:border-blue-500"
                />
              </div>

              <div className="flex items-center justify-end gap-3 pt-3 border-t border-border">
                <button
                  type="button"
                  onClick={() => setIsTransferModalOpen(false)}
                  className="px-4 py-2 bg-surfaceHighlight hover:bg-border text-main rounded-lg text-xs font-medium transition-colors"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={transferMutation.isPending}
                  className="px-4 py-2 bg-blue-600 hover:bg-blue-500 text-white rounded-lg text-xs font-bold transition-all shadow-md shadow-blue-600/20 flex items-center space-x-1.5 disabled:opacity-50"
                >
                  <ArrowLeftRight className="w-4 h-4" />
                  <span>{transferMutation.isPending ? 'Procesando...' : 'Confirmar Transferencia'}</span>
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Confirmation Modal Delete */}
      <ConfirmationModal
        isOpen={deleteConfirm.isOpen}
        title="Eliminar Movimiento"
        message="¿Estás seguro de que deseas eliminar este movimiento manual de caja?"
        onConfirm={() => {
          if (deleteConfirm.id) deleteMutation.mutate(deleteConfirm.id);
        }}
        onClose={() => setDeleteConfirm({ isOpen: false })}
        confirmText="Eliminar"
        variant="danger"
        isLoading={deleteMutation.isPending}
      />
    </div>
  );
}
