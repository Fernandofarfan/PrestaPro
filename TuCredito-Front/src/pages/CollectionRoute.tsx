import React, { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { 
  MapPin, 
  Calendar, 
  DollarSign, 
  Phone, 
  MessageCircle, 
  Printer, 
  CheckCircle, 
  RefreshCw, 
  Filter, 
  Clock, 
  User, 
  AlertTriangle,
  Navigation
} from 'lucide-react';
import { getHojaDeRuta, registrarCobroExpress, RutaCobroItem } from '../services/rutaCobranzaService';
import { getProfile } from '../services/authService';
import { formatCurrency, formatDate } from '../utils/formatters';
import { getPaymentFrequencyLabel } from '../types/enums';
import { printThermalReceipt } from '../utils/thermalPrinter';
import { sendUpcomingDueReminder, sendOverdueNotice } from '../utils/whatsappUtils';
import { useToast } from '../context/ToastContext';

export function CollectionRoute() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();

  const [selectedFrecuencia, setSelectedFrecuencia] = useState<number | undefined>(undefined);
  const [selectedDate, setSelectedDate] = useState<string>(new Date().toISOString().split('T')[0]);
  const [expressModalItem, setExpressModalItem] = useState<RutaCobroItem | null>(null);
  const [expressAmount, setExpressAmount] = useState<number>(0);
  const [paymentMethod, setPaymentMethod] = useState<number>(1); // 1: Efectivo
  const [notes, setNotes] = useState<string>('');

  const { data: lender } = useQuery({
    queryKey: ['lenderProfile'],
    queryFn: () => getProfile(),
  });

  const { data: items = [], isLoading, refetch } = useQuery({
    queryKey: ['collectionRoute', selectedDate, selectedFrecuencia],
    queryFn: () => getHojaDeRuta(selectedDate, selectedFrecuencia),
  });

  const cobroMutation = useMutation({
    mutationFn: registrarCobroExpress,
    onSuccess: (data) => {
      addToast('Cobro express registrado exitosamente', 'success');
      queryClient.invalidateQueries({ queryKey: ['collectionRoute'] });
      queryClient.invalidateQueries({ queryKey: ['loans'] });
      queryClient.invalidateQueries({ queryKey: ['cajaResumen'] });

      // Automatically offer thermal receipt print
      if (expressModalItem) {
        printThermalReceipt({
          idPago: data.idPago,
          nroCuota: expressModalItem.nroCuota,
          monto: data.montoPagado,
          fechaPago: new Date().toISOString(),
          medioPago: paymentMethod === 1 ? 'Efectivo en Calle' : 'Transferencia',
          nombreCliente: expressModalItem.nombrePrestatario,
          dniCliente: expressModalItem.dniPrestatario,
          idPrestamo: expressModalItem.idPrestamo,
          saldoRestante: data.saldoRestante
        }, lender);
      }

      setExpressModalItem(null);
    },
    onError: (err: any) => {
      addToast(err?.response?.data?.message || 'Error al registrar el cobro express', 'error');
    }
  });

  const handleOpenExpressModal = (item: RutaCobroItem) => {
    setExpressModalItem(item);
    setExpressAmount(item.saldoPendiente || item.montoCuota);
    setPaymentMethod(1);
    setNotes('');
  };

  const handleConfirmExpress = (e: React.FormEvent) => {
    e.preventDefault();
    if (!expressModalItem || expressAmount <= 0) return;

    cobroMutation.mutate({
      idCuota: expressModalItem.idCuota,
      monto: expressAmount,
      idMedioPago: paymentMethod,
      observaciones: notes
    });
  };

  const totalPorCobrar = items.reduce((acc, item) => acc + (item.saldoPendiente || item.montoCuota), 0);
  const itemsVencidos = items.filter(i => i.estaVencida).length;

  return (
    <div className="space-y-6 max-w-7xl mx-auto">
      {/* Header */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <div className="flex items-center space-x-2.5">
            <div className="p-2 rounded-xl bg-primary-500/20 text-primary-400">
              <Navigation className="w-6 h-6" />
            </div>
            <div>
              <h1 className="text-2xl font-bold text-main">Rutas de Cobranza en Calle</h1>
              <p className="text-xs text-muted">Hoja de ruta táctil y cobros express con emisión de ticket POS</p>
            </div>
          </div>
        </div>

        {/* Filters */}
        <div className="flex flex-wrap items-center gap-2.5">
          <input
            type="date"
            value={selectedDate}
            onChange={e => setSelectedDate(e.target.value)}
            className="px-3 py-2 bg-surface border border-border rounded-xl text-xs font-semibold text-main focus:outline-none focus:border-primary-500"
          />

          <select
            value={selectedFrecuencia || ''}
            onChange={e => setSelectedFrecuencia(e.target.value ? Number(e.target.value) : undefined)}
            className="px-3 py-2 bg-surface border border-border rounded-xl text-xs font-semibold text-main focus:outline-none focus:border-primary-500"
          >
            <option value="">Todas las Frecuencias</option>
            <option value="4">Diario</option>
            <option value="3">Semanal</option>
            <option value="2">Quincenal</option>
            <option value="1">Mensual</option>
          </select>

          <button
            onClick={() => refetch()}
            className="p-2 bg-surfaceHighlight hover:bg-border text-muted hover:text-main rounded-xl border border-border transition-colors"
            title="Recargar ruta"
          >
            <RefreshCw className="w-4 h-4" />
          </button>
        </div>
      </div>

      {/* Stats Summary Bar */}
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
        <div className="bg-surface border border-border rounded-2xl p-4 flex items-center justify-between">
          <div>
            <span className="text-xs text-muted font-bold uppercase">Visitas Programadas</span>
            <div className="text-2xl font-extrabold text-main mt-0.5">{items.length}</div>
          </div>
          <div className="p-3 rounded-xl bg-primary-500/10 text-primary-400">
            <User className="w-6 h-6" />
          </div>
        </div>

        <div className="bg-surface border border-border rounded-2xl p-4 flex items-center justify-between">
          <div>
            <span className="text-xs text-muted font-bold uppercase">Total a Recaudar</span>
            <div className="text-2xl font-extrabold text-secondary-400 mt-0.5">
              {formatCurrency(totalPorCobrar)}
            </div>
          </div>
          <div className="p-3 rounded-xl bg-secondary-500/10 text-secondary-400">
            <DollarSign className="w-6 h-6" />
          </div>
        </div>

        <div className="bg-surface border border-border rounded-2xl p-4 flex items-center justify-between">
          <div>
            <span className="text-xs text-muted font-bold uppercase">Cuotas Vencidas</span>
            <div className="text-2xl font-extrabold text-red-400 mt-0.5">{itemsVencidos}</div>
          </div>
          <div className="p-3 rounded-xl bg-red-500/10 text-red-400">
            <AlertTriangle className="w-6 h-6" />
          </div>
        </div>
      </div>

      {/* Route List */}
      <div className="space-y-3">
        {isLoading ? (
          <div className="py-16 text-center text-muted flex flex-col items-center">
            <RefreshCw className="w-8 h-8 text-primary-500 animate-spin mb-2" />
            <p className="text-sm">Cargando hoja de ruta...</p>
          </div>
        ) : items.length === 0 ? (
          <div className="py-16 text-center text-muted bg-surface border border-border rounded-2xl">
            <MapPin className="w-10 h-10 mx-auto mb-2 opacity-40" />
            <p className="text-base font-semibold text-main">No hay cobros programados para esta fecha</p>
            <p className="text-xs text-muted mt-1">Pruebe cambiando la fecha o filtro de frecuencia.</p>
          </div>
        ) : (
          items.map((item, index) => (
            <div 
              key={item.idCuota}
              className="bg-surface border border-border rounded-2xl p-4 md:p-5 hover:border-primary-500/40 transition-all flex flex-col md:flex-row md:items-center justify-between gap-4 shadow-sm"
            >
              {/* Client & Address */}
              <div className="flex items-start space-x-3.5">
                <div className="w-8 h-8 rounded-full bg-surfaceHighlight border border-border flex items-center justify-center font-bold text-xs text-muted shrink-0 mt-0.5">
                  {index + 1}
                </div>
                <div>
                  <div className="flex items-center space-x-2">
                    <h3 className="font-bold text-main text-base">{item.nombrePrestatario}</h3>
                    <span className={`text-[10px] font-bold uppercase px-2 py-0.5 rounded-full ${
                      item.estaVencida 
                        ? 'bg-red-500/15 text-red-400 border border-red-500/30' 
                        : 'bg-primary-500/15 text-primary-400 border border-primary-500/30'
                    }`}>
                      {item.estaVencida ? 'Vencida' : 'Al Día'}
                    </span>
                  </div>

                  <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-muted mt-1.5">
                    {item.domicilio && (
                      <span className="flex items-center gap-1">
                        <MapPin className="w-3.5 h-3.5 text-primary-400" />
                        <span className="text-main font-medium">{item.domicilio}</span>
                      </span>
                    )}
                    {item.telefono && (
                      <span className="flex items-center gap-1">
                        <Phone className="w-3.5 h-3.5 text-primary-400" />
                        <span>{item.telefono}</span>
                      </span>
                    )}
                    <span>DNI: {item.dniPrestatario}</span>
                  </div>
                </div>
              </div>

              {/* Installment Info & Action Buttons */}
              <div className="flex items-center justify-between md:justify-end gap-3 pt-3 md:pt-0 border-t md:border-t-0 border-border">
                <div className="text-left md:text-right">
                  <div className="text-xs text-muted">
                    Cuota #{item.nroCuota}/{item.totalCuotas} ({getPaymentFrequencyLabel(item.frecuenciaPago)})
                  </div>
                  <div className="text-base font-extrabold text-main">
                    {formatCurrency(item.saldoPendiente || item.montoCuota, item.moneda)}
                  </div>
                  <div className="text-[10px] text-muted">Vto: {formatDate(item.fecVto)}</div>
                </div>

                <div className="flex items-center space-x-2">
                  {/* WhatsApp Direct Reminder */}
                  {item.telefono && (
                    <button
                      onClick={() => {
                        if (item.estaVencida) {
                          sendOverdueNotice({
                            telefono: item.telefono!,
                            nombreCliente: item.nombrePrestatario,
                            nroCuota: item.nroCuota,
                            monto: item.saldoPendiente || item.montoCuota,
                            fechaVencimiento: item.fecVto,
                            idPrestamo: item.idPrestamo,
                            nombreEmpresa: lender?.nombreFantasia
                          });
                        } else {
                          sendUpcomingDueReminder({
                            telefono: item.telefono!,
                            nombreCliente: item.nombrePrestatario,
                            nroCuota: item.nroCuota,
                            monto: item.saldoPendiente || item.montoCuota,
                            fechaVencimiento: item.fecVto,
                            idPrestamo: item.idPrestamo,
                            nombreEmpresa: lender?.nombreFantasia
                          });
                        }
                      }}
                      className="p-2.5 bg-emerald-500/10 text-emerald-400 hover:bg-emerald-500/20 rounded-xl transition-colors"
                      title="Enviar mensaje WhatsApp"
                    >
                      <MessageCircle className="w-4 h-4" />
                    </button>
                  )}

                  {/* Cobro Express Button */}
                  <button
                    onClick={() => handleOpenExpressModal(item)}
                    className="px-4 py-2.5 bg-primary-600 hover:bg-primary-500 text-white text-xs font-bold rounded-xl transition-all shadow-lg shadow-primary-500/20 flex items-center space-x-1.5"
                  >
                    <CheckCircle className="w-4 h-4" />
                    <span>Cobrar</span>
                  </button>
                </div>
              </div>
            </div>
          ))
        )}
      </div>

      {/* Express Payment Modal */}
      {expressModalItem && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm animate-fade-in">
          <div className="w-full max-w-md bg-surface border border-border rounded-2xl shadow-2xl p-6 space-y-5">
            <div>
              <h3 className="text-lg font-bold text-main">Registrar Cobro Express</h3>
              <p className="text-xs text-muted mt-0.5">
                {expressModalItem.nombrePrestatario} • Cuota #{expressModalItem.nroCuota} (Préstamo #{expressModalItem.idPrestamo})
              </p>
            </div>

            <form onSubmit={handleConfirmExpress} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">
                  Monto Cobrado
                </label>
                <input
                  type="number"
                  value={expressAmount}
                  onChange={e => setExpressAmount(Number(e.target.value))}
                  min="1"
                  step="100"
                  className="w-full px-3 py-2 bg-surfaceHighlight border border-border rounded-xl text-main font-bold focus:outline-none focus:border-primary-500 text-base"
                  required
                />
                <span className="text-[11px] text-muted">
                  Saldo pendiente total: {formatCurrency(expressModalItem.saldoPendiente || expressModalItem.montoCuota, expressModalItem.moneda)}
                </span>
              </div>

              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">
                  Medio de Cobro
                </label>
                <select
                  value={paymentMethod}
                  onChange={e => setPaymentMethod(Number(e.target.value))}
                  className="w-full px-3 py-2 bg-surfaceHighlight border border-border rounded-xl text-main font-medium focus:outline-none focus:border-primary-500 text-sm"
                >
                  <option value={1}>Efectivo en Mano</option>
                  <option value={2}>Transferencia Bancaria / Virtual</option>
                </select>
              </div>

              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">
                  Observaciones / Ubicación (Opcional)
                </label>
                <input
                  type="text"
                  placeholder="Ej: Cobrado en domicilio personal"
                  value={notes}
                  onChange={e => setNotes(e.target.value)}
                  className="w-full px-3 py-2 bg-surfaceHighlight border border-border rounded-xl text-main text-xs focus:outline-none focus:border-primary-500"
                />
              </div>

              <div className="flex items-center space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setExpressModalItem(null)}
                  className="w-1/2 py-2.5 border border-border bg-surfaceHighlight hover:bg-border text-muted hover:text-main font-semibold text-xs rounded-xl transition-colors"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={cobroMutation.isPending}
                  className="w-1/2 py-2.5 bg-secondary-600 hover:bg-secondary-500 text-white font-bold text-xs rounded-xl transition-all shadow-lg shadow-secondary-600/20 flex items-center justify-center space-x-1.5"
                >
                  {cobroMutation.isPending ? <RefreshCw className="w-4 h-4 animate-spin" /> : <Printer className="w-4 h-4" />}
                  <span>{cobroMutation.isPending ? 'Procesando...' : 'Confirmar & Ticket'}</span>
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
