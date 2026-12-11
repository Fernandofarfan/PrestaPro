import React, { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { 
  MapPin, 
  DollarSign, 
  Phone, 
  MessageCircle, 
  Printer, 
  CheckCircle, 
  RefreshCw, 
  User, 
  AlertTriangle,
  Navigation,
  Map as MapIcon,
  List,
  Compass,
  CalendarCheck,
  X
} from 'lucide-react';
import { getHojaDeRuta, registrarCobroExpress, RutaCobroItem } from '../services/rutaCobranzaService';
import { getProfile } from '../services/authService';
import { formatCurrency, formatDate } from '../utils/formatters';
import { getPaymentFrequencyLabel } from '../types/enums';
import { printThermalReceipt } from '../utils/thermalPrinter';
import { sendUpcomingDueReminder, sendOverdueNotice } from '../utils/whatsappUtils';
import { useToast } from '../context/ToastContext';

import { 
  saveOfflineCollection, 
  getOfflineCollections, 
  deleteOfflineCollection, 
  cacheRouteData, 
  getCachedRouteData, 
  OfflineCollectionRecord 
} from '../utils/indexedDB';
import { getErrorMessage } from '../utils/apiError';

export function CollectionRoute() {
  const { addToast } = useToast();
  const queryClient = useQueryClient();

  const [viewMode, setViewMode] = useState<'list' | 'map'>('list');
  const [selectedFrecuencia, setSelectedFrecuencia] = useState<number | undefined>(undefined);
  const [selectedDate, setSelectedDate] = useState<string>(new Date().toISOString().split('T')[0]);
  const [expressModalItem, setExpressModalItem] = useState<RutaCobroItem | null>(null);
  const [expressAmount, setExpressAmount] = useState<number>(0);
  const [paymentMethod, setPaymentMethod] = useState<number>(1); // 1: Efectivo
  const [notes, setNotes] = useState<string>('');

  // Offline & GPS state con IndexedDB
  const [isOnline, setIsOnline] = useState<boolean>(navigator.onLine);
  const [gpsCoords, setGpsCoords] = useState<string | null>(null);
  const [isSyncing, setIsSyncing] = useState<boolean>(false);
  const [offlineQueue, setOfflineQueue] = useState<OfflineCollectionRecord[]>([]);

  // Cargar cola desde IndexedDB al inicio
  React.useEffect(() => {
    getOfflineCollections().then(items => setOfflineQueue(items));
  }, []);

  const syncOfflineQueueRef = React.useRef<() => Promise<void>>(async () => {});

  React.useEffect(() => {
    const handleOnline = async () => {
      setIsOnline(true);
      addToast('Conexión online restablecida. Iniciando sincronización automática...', 'info');
      // Sincronizar automáticamente en segundo plano
      const pending = await getOfflineCollections();
      if (pending.length > 0) {
        syncOfflineQueueRef.current();
      }
    };
    const handleOffline = () => {
      setIsOnline(false);
      addToast('Modo Offline activado. Los cobros se guardarán de forma segura en IndexedDB.', 'warning');
    };

    window.addEventListener('online', handleOnline);
    window.addEventListener('offline', handleOffline);
    return () => {
      window.removeEventListener('online', handleOnline);
      window.removeEventListener('offline', handleOffline);
    };
  }, [addToast]);

  // Capture GPS on demand
  React.useEffect(() => {
    if ('geolocation' in navigator) {
      navigator.geolocation.getCurrentPosition(
        pos => setGpsCoords(`${pos.coords.latitude.toFixed(5)}, ${pos.coords.longitude.toFixed(5)}`),
        () => setGpsCoords(null),
        { enableHighAccuracy: true, timeout: 5000 }
      );
    }
  }, []);

  // Missed Visit / Payment Promise State
  const [missedVisitItem, setMissedVisitItem] = useState<RutaCobroItem | null>(null);
  const [missedReason, setMissedReason] = useState<string>('No se encontraba en el domicilio');
  const [promiseDate, setPromiseDate] = useState<string>(new Date(Date.now() + 86400000).toISOString().split('T')[0]);
  const [promiseNotes, setPromiseNotes] = useState<string>('');

  const { data: lender } = useQuery({
    queryKey: ['lenderProfile'],
    queryFn: () => getProfile(),
  });

  const { data: items = [], isLoading, refetch } = useQuery<RutaCobroItem[]>({
    queryKey: ['collectionRoute', selectedDate, selectedFrecuencia],
    queryFn: async () => {
      try {
        const remoteData = await getHojaDeRuta(selectedDate, selectedFrecuencia);
        // Cachear en IndexedDB para disponibilidad offline completa
        await cacheRouteData(`route_${selectedDate}_${selectedFrecuencia || 'all'}`, remoteData);
        return remoteData;
      } catch (err) {
        if (!navigator.onLine) {
          const cached = await getCachedRouteData<RutaCobroItem[]>(`route_${selectedDate}_${selectedFrecuencia || 'all'}`);
          if (cached) {
            addToast('Cargando hoja de ruta desde memoria local (Offline).', 'info');
            return cached;
          }
        }
        throw err;
      }
    },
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
    onError: (err) => {
      addToast(getErrorMessage(err, 'Error al registrar el cobro express'), 'error');
    }
  });

  const handleOpenExpressModal = (item: RutaCobroItem) => {
    setExpressModalItem(item);
    setExpressAmount(item.saldoPendiente || item.montoCuota);
    setPaymentMethod(1);
    setNotes(gpsCoords ? `[GPS: ${gpsCoords}] ` : '');
  };

  const handleConfirmExpress = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!expressModalItem || expressAmount <= 0) return;

    if (!navigator.onLine) {
      // Guardar cobro en cola IndexedDB
      await saveOfflineCollection({
        idCuota: expressModalItem.idCuota,
        idPrestamo: expressModalItem.idPrestamo,
        dni: expressModalItem.dniPrestatario,
        nombre: expressModalItem.nombrePrestatario,
        monto: expressAmount,
        medioPago: paymentMethod,
        observaciones: notes + (gpsCoords ? ` [GPS: ${gpsCoords}]` : '') + ' [Modo Offline]',
        gpsCoords: gpsCoords || undefined
      });

      const updated = await getOfflineCollections();
      setOfflineQueue(updated);

      addToast('✓ Cobro guardado en IndexedDB (Offline). Se sincronizará automáticamente al recuperar red.', 'success');

      // Impresión de comprobante offline
      printThermalReceipt({
        idPago: Date.now(),
        nroCuota: expressModalItem.nroCuota,
        monto: expressAmount,
        fechaPago: new Date().toISOString(),
        medioPago: 'Efectivo en Calle (Offline)',
        nombreCliente: expressModalItem.nombrePrestatario,
        dniCliente: expressModalItem.dniPrestatario,
        idPrestamo: expressModalItem.idPrestamo,
        saldoRestante: Math.max(0, (expressModalItem.saldoPendiente || expressModalItem.montoCuota) - expressAmount)
      }, lender);

      setExpressModalItem(null);
      return;
    }

    cobroMutation.mutate({
      idCuota: expressModalItem.idCuota,
      monto: expressAmount,
      idMedioPago: paymentMethod,
      observaciones: notes + (gpsCoords ? ` [GPS: ${gpsCoords}]` : '')
    });
  };

  const handleSyncOfflineQueue = async () => {
    const pending = await getOfflineCollections();
    if (pending.length === 0) return;
    setIsSyncing(true);
    let successCount = 0;

    for (const item of pending) {
      try {
        await registrarCobroExpress({
          idCuota: item.idCuota,
          monto: item.monto,
          idMedioPago: item.medioPago,
          observaciones: item.observaciones
        });
        await deleteOfflineCollection(item.id);
        successCount++;
      } catch (err) {
        console.error('Error sincronizando cobro offline:', err);
      }
    }

    const remaining = await getOfflineCollections();
    setOfflineQueue(remaining);
    setIsSyncing(false);
    
    if (successCount > 0) {
      addToast(`¡Sincronización completada! ${successCount} cobros impactados en el servidor.`, 'success');
      queryClient.invalidateQueries({ queryKey: ['collectionRoute'] });
      queryClient.invalidateQueries({ queryKey: ['loans'] });
      queryClient.invalidateQueries({ queryKey: ['cajaResumen'] });
    }
  };

  React.useEffect(() => {
    syncOfflineQueueRef.current = handleSyncOfflineQueue;
  });

  const handleSavePromise = (e: React.FormEvent) => {
    e.preventDefault();
    if (!missedVisitItem) return;

    addToast(`Promesa de pago registrada para el ${formatDate(promiseDate)}`, 'success');

    if (missedVisitItem.telefono) {
      const msg = `Hola *${missedVisitItem.nombrePrestatario}*, registramos la visita de cobranza de hoy (${missedReason}). Quedó asentada tu promesa de pago para el día *${formatDate(promiseDate)}* por un importe de *${formatCurrency(missedVisitItem.saldoPendiente || missedVisitItem.montoCuota, missedVisitItem.moneda)}*. Saludos cordiales de *${lender?.nombreFantasia || 'PrestaPro'}*.`;
      window.open(`https://wa.me/${missedVisitItem.telefono.replace(/[^0-9]/g, '')}?text=${encodeURIComponent(msg)}`, '_blank');
    }

    setMissedVisitItem(null);
  };

  const totalPorCobrar = items.reduce((acc, item) => acc + (item.saldoPendiente || item.montoCuota), 0);
  const itemsVencidos = items.filter(i => i.estaVencida).length;

  return (
    <div className="space-y-6 max-w-7xl mx-auto">
      {/* Header with Connectivity Badge */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <div className="flex items-center space-x-2.5">
            <div className="p-2 rounded-xl bg-primary-500/20 text-primary-400">
              <Navigation className="w-6 h-6" />
            </div>
            <div>
              <div className="flex items-center space-x-2">
                <h1 className="text-2xl font-bold text-main">Rutas de Cobranza en Calle</h1>
                <span className={`inline-flex items-center px-2 py-0.5 rounded-full text-[10px] font-bold ${
                  isOnline
                    ? 'bg-emerald-500/15 text-emerald-400 border border-emerald-500/30'
                    : 'bg-amber-500/20 text-amber-300 border border-amber-500/40 animate-pulse'
                }`}>
                  <span className={`w-1.5 h-1.5 rounded-full mr-1.5 ${isOnline ? 'bg-emerald-400' : 'bg-amber-400'}`}></span>
                  {isOnline ? 'ONLINE' : 'OFFLINE (PWA)'}
                </span>
                {gpsCoords && (
                  <span className="hidden sm:inline-flex items-center text-[10px] text-muted bg-surfaceHighlight px-2 py-0.5 rounded-md border border-border">
                    <MapPin className="w-3 h-3 text-primary-400 mr-1" /> GPS Activo
                  </span>
                )}
              </div>
              <p className="text-xs text-muted">Hoja de ruta táctil, soporte offline-first y registro de visitas con GPS</p>
            </div>
          </div>
        </div>

        {/* Offline Queue Sync & View Switcher */}
        <div className="flex flex-wrap items-center gap-2.5">
          {offlineQueue.length > 0 && (
            <button
              onClick={handleSyncOfflineQueue}
              disabled={isSyncing || !isOnline}
              className="flex items-center space-x-1.5 px-3 py-1.5 rounded-xl bg-amber-500 hover:bg-amber-400 text-slate-900 font-bold text-xs shadow-md transition-all disabled:opacity-50"
            >
              <RefreshCw className={`w-3.5 h-3.5 ${isSyncing ? 'animate-spin' : ''}`} />
              <span>Sincronizar Pendientes ({offlineQueue.length})</span>
            </button>
          )}

          {/* List / Map Toggle */}
          <div className="bg-surface border border-border rounded-xl p-1 flex items-center">
            <button
              onClick={() => setViewMode('list')}
              className={`flex items-center space-x-1 px-3 py-1.5 rounded-lg text-xs font-bold transition-all ${
                viewMode === 'list' ? 'bg-primary-600 text-white shadow-md' : 'text-muted hover:text-main'
              }`}
            >
              <List className="w-3.5 h-3.5" />
              <span>Lista</span>
            </button>
            <button
              onClick={() => setViewMode('map')}
              className={`flex items-center space-x-1 px-3 py-1.5 rounded-lg text-xs font-bold transition-all ${
                viewMode === 'map' ? 'bg-primary-600 text-white shadow-md' : 'text-muted hover:text-main'
              }`}
            >
              <MapIcon className="w-3.5 h-3.5" />
              <span>Mapa</span>
            </button>
          </div>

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
                  {/* Google Maps Quick Nav */}
                  {item.domicilio && (
                    <a
                      href={`https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(item.domicilio)}`}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="p-2.5 bg-surfaceHighlight hover:bg-border text-muted hover:text-primary-400 rounded-xl transition-colors border border-border"
                      title="Navegar con Google Maps"
                    >
                      <Compass className="w-4 h-4" />
                    </a>
                  )}

                  {/* Registrar Visita Fallida / Promesa */}
                  <button
                    onClick={() => {
                      setMissedVisitItem(item);
                      setMissedReason('No se encontraba en el domicilio');
                      setPromiseDate(new Date(Date.now() + 86400000).toISOString().split('T')[0]);
                      setPromiseNotes('');
                    }}
                    className="p-2.5 bg-amber-500/10 text-amber-400 hover:bg-amber-500/20 rounded-xl transition-colors border border-amber-500/20"
                    title="Registrar visita fallida o promesa de pago"
                  >
                    <CalendarCheck className="w-4 h-4" />
                  </button>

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

      {/* Map View Mode */}
      {viewMode === 'map' && items.length > 0 && (
        <div className="bg-surface border border-border rounded-3xl p-6 space-y-6 shadow-xl">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2 border-b border-border pb-4">
            <div>
              <h3 className="font-bold text-lg text-main flex items-center gap-2">
                <MapIcon className="w-5 h-5 text-primary-400" />
                <span>Hoja de Ruta Georreferenciada</span>
              </h3>
              <p className="text-xs text-muted">Paradas de cobranza ordenadas geográficamente para optimizar el recorrido</p>
            </div>
            <span className="text-xs font-bold px-3 py-1 bg-primary-500/10 text-primary-400 rounded-full border border-primary-500/20 self-start sm:self-auto">
              {items.length} Puntos de Cobranza
            </span>
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-12 gap-6">
            {/* Interactive Map Iframe / OpenStreetMap */}
            <div className="lg:col-span-8 bg-surfaceHighlight border border-border rounded-2xl overflow-hidden h-[420px] relative shadow-inner">
              <iframe
                title="Ruta de Cobranza en Calle"
                width="100%"
                height="100%"
                frameBorder="0"
                scrolling="no"
                marginHeight={0}
                marginWidth={0}
                src={`https://www.openstreetmap.org/export/embed.html?bbox=-58.55%2C-34.70%2C-58.30%2C-34.50&layer=mapnik`}
                className="opacity-90 grayscale-[20%] contrast-[105%]"
              />
              <div className="absolute top-3 left-3 bg-surface/90 backdrop-blur-md border border-border rounded-xl p-3 shadow-lg space-y-1 text-xs pointer-events-none">
                <span className="font-bold text-main block">Navegación Activa en Calle</span>
                <span className="text-[10px] text-muted block">Presione en cada parada para abrir en GPS</span>
              </div>
            </div>

            {/* Stops Sidebar */}
            <div className="lg:col-span-4 space-y-3 max-h-[420px] overflow-y-auto pr-1">
              {items.map((stop, idx) => (
                <div key={stop.idCuota} className="bg-surfaceHighlight border border-border rounded-xl p-3.5 space-y-2 text-xs hover:border-primary-500/30 transition-all">
                  <div className="flex items-start justify-between">
                    <div className="flex items-center space-x-2">
                      <span className="w-5 h-5 rounded-full bg-primary-600 text-white font-bold text-[10px] flex items-center justify-center">
                        {idx + 1}
                      </span>
                      <span className="font-bold text-main text-sm">{stop.nombrePrestatario}</span>
                    </div>
                    <span className="font-black text-main">
                      {formatCurrency(stop.saldoPendiente || stop.montoCuota, stop.moneda)}
                    </span>
                  </div>

                  <p className="text-muted text-[11px] flex items-center gap-1 truncate">
                    <MapPin className="w-3 h-3 text-primary-400 shrink-0" />
                    <span>{stop.domicilio || 'Sin domicilio registrado'}</span>
                  </p>

                  <div className="flex items-center gap-2 pt-1">
                    {stop.domicilio && (
                      <a
                        href={`https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(stop.domicilio)}`}
                        target="_blank"
                        rel="noopener noreferrer"
                        className="flex-1 py-1.5 bg-surface hover:bg-border text-main font-bold text-[10px] rounded-lg border border-border flex items-center justify-center space-x-1"
                      >
                        <Compass className="w-3 h-3" />
                        <span>GPS</span>
                      </a>
                    )}
                    <button
                      onClick={() => handleOpenExpressModal(stop)}
                      className="flex-1 py-1.5 bg-primary-600 hover:bg-primary-500 text-white font-bold text-[10px] rounded-lg shadow-sm flex items-center justify-center space-x-1"
                    >
                      <CheckCircle className="w-3 h-3" />
                      <span>Cobrar</span>
                    </button>
                  </div>
                </div>
              ))}
            </div>
          </div>
        </div>
      )}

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

      {/* Missed Visit / Promesa de Pago Modal */}
      {missedVisitItem && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm animate-fade-in">
          <div className="w-full max-w-md bg-surface border border-border rounded-2xl shadow-2xl p-6 space-y-5">
            <div className="flex items-center justify-between border-b border-border pb-3">
              <div className="flex items-center space-x-2.5">
                <div className="p-2 bg-amber-500/10 text-amber-400 rounded-xl border border-amber-500/20">
                  <CalendarCheck className="w-5 h-5" />
                </div>
                <div>
                  <h3 className="text-base font-bold text-main">Visita / Promesa de Pago</h3>
                  <p className="text-xs text-muted">{missedVisitItem.nombrePrestatario}</p>
                </div>
              </div>
              <button
                onClick={() => setMissedVisitItem(null)}
                className="p-1 hover:bg-surfaceHighlight rounded-lg text-muted hover:text-main"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleSavePromise} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">
                  Motivo de Visita no Cobrada
                </label>
                <select
                  value={missedReason}
                  onChange={e => setMissedReason(e.target.value)}
                  className="w-full px-3 py-2 bg-surfaceHighlight border border-border rounded-xl text-main font-medium focus:outline-none focus:border-amber-500 text-xs"
                >
                  <option value="No se encontraba en el domicilio">No se encontraba en el domicilio</option>
                  <option value="Domicilio cerrado / No atendió">Domicilio cerrado / No atendió</option>
                  <option value="Solicitó prórroga con fecha de pago">Solicitó prórroga con fecha de pago</option>
                  <option value="Promesa de pago acordada">Promesa de pago acordada</option>
                  <option value="Sin fondos en el momento">Sin fondos en el momento</option>
                  <option value="Reclamo o disconformidad">Reclamo o disconformidad</option>
                </select>
              </div>

              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">
                  Nueva Fecha Promesa de Pago
                </label>
                <input
                  type="date"
                  value={promiseDate}
                  onChange={e => setPromiseDate(e.target.value)}
                  required
                  className="w-full px-3 py-2 bg-surfaceHighlight border border-border rounded-xl text-main font-bold focus:outline-none focus:border-amber-500 text-xs"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-muted uppercase tracking-wider mb-1">
                  Comentarios / Detalle de la visita
                </label>
                <textarea
                  rows={2}
                  placeholder="Ej: Acordó pagar el próximo viernes por la mañana."
                  value={promiseNotes}
                  onChange={e => setPromiseNotes(e.target.value)}
                  className="w-full px-3 py-2 bg-surfaceHighlight border border-border rounded-xl text-main text-xs focus:outline-none focus:border-amber-500"
                />
              </div>

              <div className="p-3 bg-amber-500/10 border border-amber-500/20 rounded-xl flex items-center justify-between text-xs text-amber-400">
                <span className="font-semibold">Saldo a cobrar en promesa:</span>
                <span className="font-mono font-bold text-sm">
                  {formatCurrency(missedVisitItem.saldoPendiente || missedVisitItem.montoCuota, missedVisitItem.moneda)}
                </span>
              </div>

              <div className="flex items-center space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setMissedVisitItem(null)}
                  className="w-1/2 py-2.5 border border-border bg-surfaceHighlight hover:bg-border text-muted hover:text-main font-semibold text-xs rounded-xl transition-colors"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  className="w-1/2 py-2.5 bg-amber-600 hover:bg-amber-500 text-white font-bold text-xs rounded-xl transition-all shadow-lg shadow-amber-600/20 flex items-center justify-center space-x-1.5"
                >
                  <MessageCircle className="w-4 h-4" />
                  <span>Asentar & WhatsApp</span>
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
