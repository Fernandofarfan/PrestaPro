import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getResumenCaja, getMovimientosCaja, crearMovimientoCaja, eliminarMovimientoCaja, transferirCajas } from '../services/cajaService';
import { 
  Wallet, 
  ArrowUpRight, 
  ArrowDownLeft, 
  Plus, 
  Download, 
  FileSpreadsheet, 
  Calendar, 
  Trash2, 
  CheckCircle2, 
  AlertTriangle, 
  Building2, 
  DollarSign, 
  CreditCard,
  RefreshCw,
  Search,
  Filter,
  ArrowLeftRight,
  Layers,
  Smartphone,
  X
} from 'lucide-react';
import { formatCurrency, formatDate } from '../utils/formatters';
import { exportToPDF } from '../utils/pdfGenerator';
import { exportToExcel } from '../utils/excelGenerator';
import { ConfirmationModal } from '../components/ui/ConfirmationModal';
import { useToast } from '../context/ToastContext';
import { NuevoMovimientoCajaDTO, TransferenciaCajasDTO } from '../types';

export function CashManagement() {
  const queryClient = useQueryClient();
  const { addToast } = useToast();

  const [selectedDate, setSelectedDate] = useState<string>(new Date().toISOString().split('T')[0]);
  const [filterTipo, setFilterTipo] = useState<string>('Todos');
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [isArqueoOpen, setIsArqueoOpen] = useState(false);
  const [isTransferModalOpen, setIsTransferModalOpen] = useState(false);
  const [deleteConfirm, setDeleteConfirm] = useState<{ isOpen: boolean; id?: number }>({ isOpen: false });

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

  // Queries
  const { data: resumen, isLoading: isLoadingResumen, refetch: refetchResumen } = useQuery({
    queryKey: ['resumenCaja', selectedDate],
    queryFn: () => getResumenCaja(selectedDate)
  });

  const { data: movimientos, isLoading: isLoadingMovimientos } = useQuery({
    queryKey: ['movimientosCaja', selectedDate, filterTipo],
    queryFn: () => getMovimientosCaja(undefined, undefined, filterTipo)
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
    onError: (err: any) => {
      addToast(err?.response?.data?.message || 'Error al registrar el movimiento', 'error');
    }
  });

  const transferMutation = useMutation({
    mutationFn: transferirCajas,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['resumenCaja'] });
      queryClient.invalidateQueries({ queryKey: ['movimientosCaja'] });
      addToast('Transferencia interna entre cuentas realizada exitosamente', 'success');
      setIsTransferModalOpen(false);
      setTransferData({ cuentaOrigen: 'Efectivo', cuentaDestino: 'Banco', monto: 0, observaciones: '' });
    },
    onError: (err: any) => {
      addToast(err?.response?.data?.message || 'Error al realizar la transferencia entre cuentas', 'error');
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
    onError: (err: any) => {
      addToast(err?.response?.data?.message || 'No se pudo eliminar el movimiento', 'error');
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
            Caja y Tesorería
          </h1>
          <p className="text-muted text-sm mt-1">
            Control de flujo de fondos, ingresos por cobranza, egresos de préstamos y arqueo diario.
          </p>
        </div>

        <div className="flex items-center gap-2 flex-wrap">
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
            className="flex items-center gap-1.5 px-3.5 py-2 bg-amber-500/10 hover:bg-amber-500/20 text-amber-400 border border-amber-500/30 rounded-lg transition-colors text-sm font-medium"
          >
            <CheckCircle2 className="h-4 w-4" />
            <span>Arqueo de Caja</span>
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

      {/* Movements Section */}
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
          <table className="w-full text-left text-sm">
            <thead className="bg-surfaceHighlight/50 text-muted uppercase text-xs border-b border-border">
              <tr>
                <th className="px-5 py-3 font-semibold">ID</th>
                <th className="px-5 py-3 font-semibold">Fecha</th>
                <th className="px-5 py-3 font-semibold">Tipo</th>
                <th className="px-5 py-3 font-semibold">Concepto</th>
                <th className="px-5 py-3 font-semibold">Medio</th>
                <th className="px-5 py-3 font-semibold text-right">Monto</th>
                <th className="px-5 py-3 font-semibold text-center">Acciones</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {isLoadingMovimientos ? (
                <tr>
                  <td colSpan={7} className="px-5 py-8 text-center text-muted">
                    <div className="flex items-center justify-center gap-2">
                      <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-primary-500"></div>
                      <span>Cargando movimientos...</span>
                    </div>
                  </td>
                </tr>
              ) : !movimientos || movimientos.length === 0 ? (
                <tr>
                  <td colSpan={7} className="px-5 py-12 text-center text-muted">
                    <Wallet className="h-10 w-10 mx-auto mb-2 text-gray-500 opacity-40" />
                    <p className="font-medium">No se encontraron movimientos registrados</p>
                    <p className="text-xs text-muted mt-1">Registra cobros, préstamos o movimientos manuales para ver el flujo.</p>
                  </td>
                </tr>
              ) : (
                movimientos.map((m) => {
                  const isIngreso = m.tipo === 'Ingreso';
                  const isAuto = m.idPago != null || m.idPrestamo != null;

                  return (
                    <tr key={m.idMovimiento} className="hover:bg-surfaceHighlight/40 transition-colors">
                      <td className="px-5 py-3.5 text-muted font-mono text-xs">
                        #{m.idMovimiento}
                      </td>
                      <td className="px-5 py-3.5 text-main font-medium">
                        {formatDate(m.fecha)}
                      </td>
                      <td className="px-5 py-3.5">
                        <span className={`inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-xs font-semibold ${
                          isIngreso ? 'bg-emerald-500/10 text-emerald-400' : 'bg-rose-500/10 text-rose-400'
                        }`}>
                          {isIngreso ? <ArrowDownLeft className="h-3 w-3" /> : <ArrowUpRight className="h-3 w-3" />}
                          {m.tipo}
                        </span>
                      </td>
                      <td className="px-5 py-3.5">
                        <div className="font-medium text-main">{m.concepto}</div>
                        {m.observaciones && (
                          <div className="text-xs text-muted mt-0.5">{m.observaciones}</div>
                        )}
                      </td>
                      <td className="px-5 py-3.5 text-muted text-xs">
                        <span className="px-2 py-0.5 rounded bg-surfaceHighlight border border-border">
                          {m.medioPago || 'Efectivo'}
                        </span>
                      </td>
                      <td className="px-5 py-3.5 text-right font-bold font-mono">
                        <span className={isIngreso ? 'text-emerald-400' : 'text-rose-400'}>
                          {isIngreso ? '+' : '-'}{formatCurrency(m.monto)}
                        </span>
                      </td>
                      <td className="px-5 py-3.5 text-center">
                        {!isAuto ? (
                          <button
                            onClick={() => setDeleteConfirm({ isOpen: true, id: m.idMovimiento })}
                            className="p-1 text-muted hover:text-rose-400 transition-colors"
                            title="Eliminar movimiento manual"
                          >
                            <Trash2 className="h-4 w-4" />
                          </button>
                        ) : (
                          <span className="text-xs text-muted italic">Auto</span>
                        )}
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* Modal Nuevo Movimiento */}
      {isModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm">
          <div className="bg-surface border border-border rounded-xl shadow-2xl max-w-md w-full p-6 animate-in fade-in zoom-in-95">
            <h3 className="text-lg font-bold text-main mb-4 flex items-center gap-2">
              <Plus className="h-5 w-5 text-primary-500" />
              Nuevo Movimiento de Caja
            </h3>

            <form
              onSubmit={(e) => {
                e.preventDefault();
                createMutation.mutate(formData);
              }}
              className="space-y-4"
            >
              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1.5">Tipo de Movimiento</label>
                <div className="grid grid-cols-2 gap-2">
                  <button
                    type="button"
                    onClick={() => setFormData({ ...formData, tipo: 'Ingreso' })}
                    className={`py-2 px-3 rounded-lg text-sm font-semibold border transition-colors flex items-center justify-center gap-1.5 ${
                      formData.tipo === 'Ingreso'
                        ? 'bg-emerald-500/20 text-emerald-400 border-emerald-500'
                        : 'bg-surfaceHighlight text-muted border-border'
                    }`}
                  >
                    <ArrowDownLeft className="h-4 w-4" />
                    Ingreso (+)
                  </button>
                  <button
                    type="button"
                    onClick={() => setFormData({ ...formData, tipo: 'Egreso' })}
                    className={`py-2 px-3 rounded-lg text-sm font-semibold border transition-colors flex items-center justify-center gap-1.5 ${
                      formData.tipo === 'Egreso'
                        ? 'bg-rose-500/20 text-rose-400 border-rose-500'
                        : 'bg-surfaceHighlight text-muted border-border'
                    }`}
                  >
                    <ArrowUpRight className="h-4 w-4" />
                    Egreso (-)
                  </button>
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1.5">Concepto / Motivo</label>
                <input
                  type="text"
                  required
                  placeholder="Ej: Aporte de capital, Gasto de librería, Retiro de socio"
                  value={formData.concepto}
                  onChange={(e) => setFormData({ ...formData, concepto: e.target.value })}
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-primary-500"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1.5">Monto ($)</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0.01"
                    required
                    placeholder="0.00"
                    value={formData.monto || ''}
                    onChange={(e) => setFormData({ ...formData, monto: parseFloat(e.target.value) || 0 })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm font-bold focus:outline-none focus:border-primary-500"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1.5">Medio de Pago</label>
                  <select
                    value={formData.medioPago}
                    onChange={(e) => setFormData({ ...formData, medioPago: e.target.value })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-primary-500"
                  >
                    <option value="Efectivo">Efectivo</option>
                    <option value="Transferencia">Transferencia Bancaria</option>
                    <option value="MercadoPago">MercadoPago / Billetera</option>
                    <option value="Cheque">Cheque</option>
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1.5">Observaciones (Opcional)</label>
                <textarea
                  rows={2}
                  placeholder="Detalles adicionales..."
                  value={formData.observaciones}
                  onChange={(e) => setFormData({ ...formData, observaciones: e.target.value })}
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-sm focus:outline-none focus:border-primary-500"
                />
              </div>

              <div className="flex items-center justify-end gap-3 pt-3 border-t border-border">
                <button
                  type="button"
                  onClick={() => setIsModalOpen(false)}
                  className="px-4 py-2 bg-surfaceHighlight hover:bg-border text-main rounded-lg text-sm font-medium transition-colors"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={createMutation.isPending}
                  className="px-4 py-2 bg-primary-600 hover:bg-primary-700 text-white rounded-lg text-sm font-medium transition-colors shadow-md shadow-primary-600/20 disabled:opacity-50"
                >
                  {createMutation.isPending ? 'Guardando...' : 'Guardar Movimiento'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal Arqueo de Caja */}
      {isArqueoOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm">
          <div className="bg-surface border border-border rounded-xl shadow-2xl max-w-md w-full p-6 animate-in fade-in zoom-in-95">
            <h3 className="text-lg font-bold text-main mb-3 flex items-center gap-2">
              <CheckCircle2 className="h-5 w-5 text-amber-500" />
              Arqueo de Caja y Cierre Diario
            </h3>
            <p className="text-xs text-muted mb-4">
              Ingresa el total de dinero físico contado en el cajón para verificar si cuadra con el saldo teórico registrado en el sistema.
            </p>

            <div className="space-y-4">
              <div className="p-3 bg-surfaceHighlight rounded-lg flex justify-between items-center">
                <span className="text-sm text-muted">Saldo Teórico en Efectivo:</span>
                <span className="font-bold text-main font-mono text-base">
                  {formatCurrency(resumen?.saldoEfectivo || 0)}
                </span>
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1.5">
                  Efectivo Físico Contado ($)
                </label>
                <input
                  type="number"
                  step="0.01"
                  placeholder="0.00"
                  value={efectivoContado || ''}
                  onChange={(e) => setEfectivoContado(parseFloat(e.target.value) || 0)}
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-lg font-bold font-mono focus:outline-none focus:border-amber-500"
                />
              </div>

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
                    {Math.abs(diferenciaArqueo) < 0.01 ? 'No hay discrepancias' : 'Diferencia vs sistema'}
                  </div>
                </div>
                <div className="text-xl font-bold font-mono">
                  {formatCurrency(diferenciaArqueo)}
                </div>
              </div>

              <div className="flex items-center justify-end gap-3 pt-3 border-t border-border">
                <button
                  onClick={() => setIsArqueoOpen(false)}
                  className="px-4 py-2 bg-primary-600 hover:bg-primary-700 text-white rounded-lg text-sm font-medium transition-colors"
                >
                  Listo
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Modal Transferencia Interna entre Cuentas */}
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
        onCancel={() => setDeleteConfirm({ isOpen: false })}
      />
    </div>
  );
}
