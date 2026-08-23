export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface Prestamista {
  id: number;
  nombre: string;
  apellido: string;
  usuario: string;
  correo: string;
  nombreFantasia?: string;
  cuit?: string;
  direccion?: string;
  telefono?: string;
  tasaMoraDiaria?: number;
  diasGracia?: number;
  politicaCobranza?: string;
  rol?: string;
  sucursal?: string;
  empresaId?: number;
  planSuscripcion?: string;
  estadoSuscripcion?: string;
  fechaVencimientoSuscripcion?: string;
  limiteCreditosActivos?: number;
  limiteEfectivoCobrador?: number;
  logoUrl?: string;
  colorPrimario?: string;
}

export interface PrestamistaLoginResponse {
  token: string;
  refreshToken?: string;
  prestamista: Prestamista;
}

export interface PrestatarioDTO {
  dni: number;
  nombre: string;
  apellido: string;
  telefono: string;
  domicilio: string;
  correo: string;
  esActivo: boolean;
  saldoAFavor?: number;
  garanteNombre?: string;
  garanteApellido?: string;
  garanteDni?: string;
  garanteTelefono?: string;
  garanteDomicilio?: string;
  garanteCorreo?: string;
}

export interface CuotaVencerDTO {
  idCuota: number;
  idPrestamo: number;
  nroCuota: number;
  monto: number;
  fechaVencimiento: string;
  nombrePrestatario: string;
  apellidoPrestatario: string;
  dniPrestatario: number;
}

export interface PrestamoDTO {
  idPrestamo?: number;
  dniPrestatario: number;
  nombrePrestatario: string;
  montoOtorgado: number;
  cantidadCtas: number;
  idEstado: number; // 1: Activo, 2: Finalizado, 3: Eliminado, 4: Archivado, 5: Refinanciado
  fechaOtorgamiento: string;
  fec1erVto: string;
  idSistAmortizacion: number; // 1: Francés, 2: Alemán, 3: Americano, 4: Directo
  tasaInteres: number;
  frecuenciaPago?: number; // 1: Mensual, 2: Quincenal, 3: Semanal, 4: Diario
  moneda: string;
  excluirDomingos?: boolean;
  excluirFeriados?: boolean;
  gastosAdministrativos?: number;
  seguroVida?: number;
  hashContrato?: string;
}

export interface PagoInputDTO {
  idCuota: number;
  monto: number;
  fechaPago: string;
  descuento: number;
  recargo: number;
  idMedioPago: number;
  cotizacion?: number;
}

export interface PagoOutputDTO {
  idPago: number;
  nroCuota: number;
  cantidadTotalCuotas?: number;
  monto: number;
  fecPago: string;
  medioPago: number;
  estado: string;
  nombreCliente?: string;
  apellidoCliente?: string;
  dniCliente?: number;
}

export interface DashboardKpisDTO {
  totalPrestadoHistorico: number;
  capitalPendiente: number;
  totalCobrado: number;
  totalInteresCobrado: number;
  totalEnMora: number;
  porcentajeMorosidad: number;
  rentabilidad: number;
}

export interface SimulacionPrestamoEntryDTO {
  montoPrestamo: number;
  cantidadCuotas: number;
  interesMensual: number; // Tasa
  fechaInicio?: string;
  redondeoMultiplo?: number;
  idSistAmortizacion?: number;
  frecuenciaPago?: number;
  moneda?: string;
  excluirDomingos?: boolean;
}

export interface CuotaSimuladaDTO {
  numeroCuota: number;
  monto: number;
  capital: number;
  interes: number;
  saldoRestante: number;
  fechaVencimiento: string;
}

export interface SimulacionPrestamoOutputDTO {
  montoCuota: number;
  totalAPagar: number;
  detalleCuotas: CuotaSimuladaDTO[];
  tasaEfectivaAnual?: number;
  nuevoTotalAPagar?: number;
  ahorroPorPagoAnticipado?: number;
}

export interface GraficoDatoDTO {
  etiqueta: string;
  valor: number;
}

export interface SerieTiempoDTO {
  anio: number;
  mes: number;
  valor: number;
}

export interface CuotaInputDTO {
  idPrestamo: number;
  monto: number;
  nroCuota: number;
  fecVto: string;
  interes: number;
}

export interface Cuota {
  idCuota: number;
  idPrestamo: number;
  nroCuota: number;
  monto: number;
  fecVto: string;
  idEstado: number;
  interes?: number;
  saldoPendiente?: number;
  idPrestamoNavigation?: {
    dniPrestatarioNavigation?: {
      nombre: string;
      apellido: string;
    }
  }
}

export interface DocumentoDTO {
  idDocumento: number;
  tipoDocumento: string;
  nombreOriginal: string;
  fechaSubida: string;
}

export interface EvaluacionCrediticiaRequestDTO {
  cuit: number;
  montoSolicitado: number;
  cuotaEstimada: number;
  ingresoMensual?: number;
}

export interface EvaluacionCrediticiaResponseDTO {
  estado: string;
  motivo: string;
  montoMaximoSugerido?: number;
  situacionBcra: string;
  detalleRiesgo: string;
}

export interface ResumenPrestamoDTO {
  idPrestamo: number;
  cantidadCuotasOriginales: number;
  cantidadCuotasEfectivas: number;
  mesesActivo: number;
  estadoPrestamo: number;
}

export interface MorosidadDetalleDTO {
  cliente: string;
  fechaVencimiento: string;
  diasAtraso: number;
  montoAdeudado: number;
}

export interface TramoMoraDTO {
  rango: string;
  montoTotal: number;
  cantidadCuotas: number;
  cantidadPrestatarios: number;
  porcentajeDelTotal: number;
}

export interface AgingMoraDTO {
  totalCarteraVigente: number;
  totalCarteraEnMora: number;
  tramos: TramoMoraDTO[];
}

export interface AnalistaTasaDTO {
  tasaPromedioGlobal: number;
  distribucionPorRango: GraficoDatoDTO[];
}

export interface TransactionDTO {
  type: string;
  date: string;
  amount: number;
  entityName: string;
  status: string;
}

export interface AuditLog {
  id: number;
  entityName: string;
  action: string;
  timestamp: string;
  userId: string;
  entityId: string;
}

export interface AuditLogResponse {
  total: number;
  pagina: number;
  tamano: number;
  items: AuditLog[];
}

// Tipos del Módulo de Caja y Tesorería
export interface CajaMovimientoDTO {
  idMovimiento: number;
  fecha: string;
  tipo: 'Ingreso' | 'Egreso';
  concepto: string;
  monto: number;
  medioPago?: string;
  idPrestamo?: number;
  idPago?: number;
  observaciones?: string;
  fechaCreacion: string;
}

export interface NuevoMovimientoCajaDTO {
  tipo: 'Ingreso' | 'Egreso';
  concepto: string;
  monto: number;
  medioPago?: string;
  observaciones?: string;
}

export interface ResumenCajaDTO {
  fecha: string;
  saldoTotal: number;
  saldoEfectivo: number;
  saldoBancos: number;
  saldoBilleteras?: number;
  ingresosDelDia: number;
  egresosDelDia: number;
  cobranzasMonto: number;
  prestamosOtorgadosMonto: number;
  movimientosRecientes: CajaMovimientoDTO[];
}

export interface TransferenciaCajasDTO {
  cuentaOrigen: string;
  cuentaDestino: string;
  monto: number;
  observaciones?: string;
}

// Tipos de Refinanciación
export interface RefinanciarPrestamoRequestDTO {
  idPrestamoAnterior: number;
  cantidadCuotasNuevas: number;
  nuevaTasaInteres: number;
  idSistAmortizacion?: number;
  frecuenciaPago?: number;
  fecha1erVencimiento?: string;
  descuentoQuitaMora?: number;
}

export interface RefinanciacionPreviewDTO {
  idPrestamoOriginal: number;
  capitalPendiente: number;
  interesesPendientes: number;
  punitoriosMora: number;
  deudaTotalConsolidada: number;
  quitaPropuesta: number;
  nuevoMontoAFinanciar: number;
  cuotasPendientesCount: number;
  cuotasVencidasCount: number;
}

// Tipos de Cancelación Anticipada (Payoff / Libre Deuda)
export interface PayoffPreviewDTO {
  idPrestamo: number;
  dniPrestatario: number;
  nombrePrestatario: string;
  moneda: string;
  cuotasTotales: number;
  cuotasPagadas: number;
  cuotasPendientes: number;
  saldoTotalSinDescuento: number;
  capitalPendienteNeto: number;
  interesesFuturosBonificados: number;
  moraAcumulada: number;
  totalLiquidacion: number;
  ahorroTotal: number;
  fechaCalculo: string;
}

export interface PayoffRequestDTO {
  idPrestamo: number;
  montoLiquidacion: number;
  idMedioPago?: number;
  descuentoQuitaMora?: number;
  observaciones?: string;
}

// Tipos de Scoring Crediticio PrestaPro
export interface CreditScoringDTO {
  dni: number;
  nombreCompleto: string;
  score: number;
  categoria: 'A+' | 'A' | 'B' | 'C' | 'D';
  nivelRiesgo: string;
  porcentajePuntualidad: number;
  totalPrestamosHistoricos: number;
  prestamosCanceladosExitosamente: number;
  cuotasVencidasActualmente: number;
  montoMaximoSugerido: number;
  bcraSituacion?: number;
  bcraDenominacion?: string;
  factoresPositivos: string[];
  factoresNegativos: string[];
  recomendacion: string;
}

// Tipos de Verificación de Recibo
export interface ReceiptVerificationDTO {
  valido: boolean;
  idPago: number;
  numeroComprobante: string;
  fechaPago: string;
  monto: number;
  moneda: string;
  estado: string;
  medioPago: string;
  idPrestamo: number;
  nroCuota: number;
  totalCuotas?: number;
  prestatarioNombre: string;
  prestatarioDni: string;
  prestamistaNombre: string;
  prestamistaCuit: string;
  prestamistaDireccion: string;
  saldoRestante: number;
  fechaVerificacion: string;
}

// Analytics & Business Intelligence
export interface CashflowPeriodDTO {
  periodo: string;
  fechaInicio: string;
  fechaFin: string;
  cobranzaEsperada: number;
  cobranzaPonderadaRiesgo: number;
  egresosEstimados: number;
  flujoNetoProyectado: number;
  cantidadCuotasAVencer: number;
}

export interface CashflowForecastDTO {
  totalCobranzasProyectadas30Dias: number;
  totalCobranzasProyectadas60Dias: number;
  totalCobranzasProyectadas90Dias: number;
  totalCobranzasProyectadas180Dias: number;
  saldoCajaDisponibleActual: number;
  periodos: CashflowPeriodDTO[];
}

export interface VintageCohortDTO {
  mesOrigen: string;
  capitalColocado: number;
  cantidadCreditos: number;
  moraM1Percent: number;
  moraM2Percent: number;
  moraM3Percent: number;
  recuperoPercent: number;
  estadoCosecha: string;
}

export interface VintageAnalysisDTO {
  cosechas: VintageCohortDTO[];
  moraPromedio30Dias: number;
  moraPromedio60Dias: number;
  moraPromedio90Dias: number;
}

export interface PortfolioPerformanceDTO {
  tirAnualizadaPonderada: number;
  rendimientoEfectivoMensual: number;
  capitalColocadoTotal: number;
  capitalPendienteRecupero: number;
  interesesTotalesPercibidos: number;
  nplRatio: number;
  par30: number;
  par60: number;
  par90: number;
  totalCreditosActivos: number;
  totalPrestatariosActivos: number;
}

// Notificaciones & Recordatorios
export interface NotificationItemDTO {
  id: string;
  fecha: string;
  dni: number;
  nombrePrestatario: string;
  telefono: string;
  canal: string;
  tipoPlantilla: string;
  mensaje: string;
  estado: string;
  urlAccion?: string;
}

export interface NotificationSummaryDTO {
  recordatoriosHoyPendientes: number;
  avisosMoraPendientes: number;
  totalNotificacionesEnviadasMes: number;
  ultimasNotificaciones: NotificationItemDTO[];
}

export interface NotificationTemplatePreviewDTO {
  tipoPlantilla: string;
  titulo: string;
  contenidoGenerado: string;
  urlWhatsApp: string;
}

export interface SendNotificationRequestDTO {
  dni: number;
  idPrestamo?: number;
  idCuota?: number;
  canal?: string;
  tipoPlantilla: string;
  mensajePersonalizado?: string;
}

// Cobros Online & Webhooks
export interface GenerarCobroOnlineRequestDTO {
  idCuota: number;
  monto: number;
  concepto?: string;
  metodoPreferido?: string;
}

export interface GenerarCobroOnlineResponseDTO {
  externalReference: string;
  paymentLink: string;
  qrCodeContent: string;
  monto: number;
  titular: string;
  fechaExpiracion: string;
}

export interface WebhookProcessResultDTO {
  exitoso: boolean;
  mensaje: string;
  idPago?: number;
  idCuota?: number;
  montoCobrado: number;
  estadoCuotaResultante: string;
  fechaProcesamiento: string;
}

export interface RefinanciarPrestamoRequestDTO {
  idPrestamoAnterior: number;
  cantidadCuotasNuevas: number;
  nuevaTasaInteres: number;
  idSistAmortizacion?: number;
  frecuenciaPago?: number;
  fecha1erVencimiento?: string;
  descuentoQuitaMora?: number;
}

export interface RefinanciacionPreviewDTO {
  idPrestamoOriginal: number;
  capitalPendiente: number;
  interesesPendientes: number;
  punitoriosMora: number;
  deudaTotalConsolidada: number;
  quitaPropuesta: number;
  nuevoMontoAFinanciar: number;
  cuotasVencidasCount: number;
  cuotasPendientesCount: number;
}

export interface PayoffPreviewDTO {
  idPrestamo: number;
  dniPrestatario: number;
  nombrePrestatario: string;
  moneda: string;
  cuotasTotales: number;
  cuotasPagadas: number;
  cuotasPendientes: number;
  saldoTotalSinDescuento: number;
  capitalPendienteNeto: number;
  interesesFuturosBonificados: number;
  moraAcumulada: number;
  totalLiquidacion: number;
  ahorroTotal: number;
  fechaCalculo: string;
}

export interface PayoffRequestDTO {
  idPrestamo: number;
  montoLiquidacion: number;
  idMedioPago?: number;
  descuentoQuitaMora?: number;
  observaciones?: string;
}

export interface CierreCajaRequestDTO {
  saldoFisicoDeclarado: number;
  observaciones?: string;
  fechaCierre?: string;
}

export interface CierreCajaResponseDTO {
  idCierre: number;
  fechaCierre: string;
  saldoInicial: number;
  totalIngresos: number;
  totalEgresos: number;
  saldoTeoricoSistema: number;
  saldoFisicoDeclarado: number;
  diferencia: number;
  estado: string;
  observaciones?: string;
  fechaCreacion: string;
}

export interface MiembroEquipoDTO {
  id: number;
  nombre: string;
  apellido: string;
  usuario: string;
  correo: string;
  rol: string;
  sucursal?: string;
  esActivo: boolean;
}

export interface CrearMiembroEquipoRequestDTO {
  nombre: string;
  apellido: string;
  usuario: string;
  correo: string;
  contrasenia: string;
  rol: string;
  sucursal?: string;
}

export interface OfflineCobroDTO {
  idOffline: string;
  idCuota: number;
  idPrestamo: number;
  nroCuota: number;
  nombrePrestatario: string;
  monto: number;
  idMedioPago: number;
  medioPagoNombre: string;
  observaciones?: string;
  fechaCobro: string;
  sincronizado: boolean;
}

export interface PagoCascadaRequestDTO {
  idPrestamo: number;
  montoTotal: number;
  idMedioPago?: number;
  fechaPago?: string;
  observaciones?: string;
}

export interface PagoDetalleCascadaDTO {
  idPago: number;
  idCuota: number;
  nroCuota: number;
  montoAplicado: number;
  moraImputada: number;
  interesImputado: number;
  capitalImputado: number;
  saldoRestanteCuota: number;
  cuotaTotalmenteSaldada: boolean;
}

export interface PagoCascadaResponseDTO {
  idPrestamo: number;
  montoTotalAbonado: number;
  montoMoraTotal: number;
  montoInteresTotal: number;
  montoCapitalTotal: number;
  cuotasCanceladasCount: number;
  cuotasParcialesCount: number;
  saldoRestantePrestamo: number;
  prestamoFinalizado: boolean;
  detallePagos: PagoDetalleCascadaDTO[];
  mensaje: string;
}

export interface RendicionCobradorDTO {
  idCobrador: number;
  nombreCobrador: string;
  usuario: string;
  sucursal: string;
  fecha: string;
  cantidadCobros: number;
  totalCobrado: number;
  totalEfectivo: number;
  totalDigital: number;
  cobrosDetalle: PagoOutputDTO[];
}

export interface RendicionCobradorResumenDTO {
  fecha: string;
  totalRecaudadoEquipo: number;
  totalOperacionesEquipo: number;
  rendiciones: RendicionCobradorDTO[];
}

export interface RecepcionBovedaRequestDTO {
  idCobrador: number;
  montoEfectivoRecibido: number;
  montoDigital: number;
  observaciones?: string;
}

export interface EntregaBovedaDTO {
  idEntrega: number;
  numeroActa: string;
  idCobrador: number;
  nombreCobrador: string;
  idSupervisor: number;
  nombreSupervisor: string;
  fechaHora: string;
  montoEfectivo: number;
  montoDigital: number;
  totalRendido: number;
  cantidadCobros: number;
  estado: string;
  observaciones?: string;
  hashComprobante?: string;
}

export interface TenantSummaryDTO {
  idEmpresa: number;
  nombreEmpresa: string;
  administradorNombre: string;
  administradorEmail: string;
  usuario: string;
  telefono?: string;
  planSuscripcion: string;
  estadoSuscripcion: string;
  fechaVencimientoSuscripcion?: string;
  totalCreditosActivos: number;
  capitalColocadoHistorico: number;
  saldoEnCalleActivo: number;
  totalCobradoresActivos: number;
  totalPrestatarios: number;
  esActivo: boolean;
  fechaAlta: string;
}

export interface SuperAdminDashboardStatsDTO {
  totalEmpresasRegistradas: number;
  empresasActivas: number;
  empresasSuspendidas: number;
  totalCreditosProcesadosRed: number;
  volumenColocadoTotalRed: number;
  recaudacionTotalMensualSaaS: number;
  totalUsuariosCobradoresRed: number;
  tenants: TenantSummaryDTO[];
}

export interface UpdateTenantPlanRequestDTO {
  idEmpresa: number;
  planSuscripcion: string;
  estadoSuscripcion: string;
  fechaVencimientoSuscripcion?: string;
  limiteCreditosActivos: number;
  limiteEfectivoCobrador: number;
}

export interface UpdateTenantBrandingDTO {
  nombreFantasia?: string;
  cuit?: string;
  direccion?: string;
  telefono?: string;
  logoUrl?: string;
  colorPrimario?: string;
}
