# 🗄️ Arquitectura y Especificación de Base de Datos

> **PrestaPro v2.0 Enterprise Data Layer**  
> Documento técnico que describe el modelo relacional, las entidades del dominio, las políticas multi-tenant, índices de rendimiento y esquemas de Disaster Recovery.

---

## 1. Diagrama Entidad-Relación Conceptual

```mermaid
erDiagram
    PRESTAMISTA ||--o{ PRESTATARIO : "gestiona"
    PRESTAMISTA ||--o{ PRESTAMO : "otorga"
    PRESTAMISTA ||--o{ CAJA_MOVIMIENTO : "registra"
    PRESTAMISTA ||--o{ CIERRE_CAJA : "ejecuta"
    PRESTAMISTA ||--o{ ENTREGA_BOVEDA : "recibe_o_envia"
    PRESTAMISTA ||--o{ REFRESH_TOKEN : "posee"
    
    PRESTATARIO ||--o{ PRESTAMO : "solicita"
    PRESTATARIO ||--o{ GARANTE : "respalda"
    
    PRESTAMO ||--|{ CUOTA : "contiene"
    PRESTAMO ||--o{ DOCUMENTO : "asocia"
    PRESTAMO }|--|| SIST_AMORTIZACION : "utiliza"
    PRESTAMO }|--|| ESTADOS_PRESTAMO : "tiene_estado"
    
    CUOTA ||--o{ PAGO : "recibe"
    CUOTA }|--|| ESTADOS_CUOTA : "tiene_estado"
    
    PAGO }|--|| MEDIOS_DE_PAGO : "procesado_por"
```

---

## 2. Detalle de Tablas y Entidades de Dominio

### 🏢 `Prestamistas` (Financieras / Inquilinos y Miembros de Equipo)
- **`Id`** (PK, int, Identity): Identificador único de la entidad o usuario.
- **`Nombre`**, **`Apellido`** (nvarchar(50)): Nombre del titular u operador.
- **`Usuario`** (nvarchar(50), Unique): Nombre de usuario para login.
- **`Correo`** (nvarchar(100)): Correo electrónico corporativo.
- **`ContraseniaHash`** (nvarchar(255)): Hash criptográfico (PBKDF2 / Argon2 / ASP.NET Identity).
- **`Rol`** (nvarchar(30)): Rol asignado (`SuperAdmin`, `Admin`, `Supervisor`, `Operador`, `Cobrador`, `Auditor`).
- **`EmpresaId`** (int, Nullable): ID del inquilino padre al que pertenece (si es miembro del equipo). Si es null, es la cuenta principal.
- **`Sucursal`** (nvarchar(100)): Nombre de la sucursal asignada.
- **`TasaMoraDiaria`** (decimal(5,2)): Tasa punitoria por defecto (ej. 1.00% diario).
- **`DiasGracia`** (int): Días de tolerancia antes de computar recargos.
- **`ColorPrimario`** / **`LogoUrl`** (nvarchar): Marca blanca del inquilino.
- **`PlanSuscripcion`** (nvarchar(30)): Plan SaaS (`Starter`, `Pro`, `Enterprise`).

### 👤 `Prestatarios` (Clientes / Deudores)
- **`Dni`** (PK, int): Documento de identidad único del cliente.
- **`Nombre`**, **`Apellido`** (varchar(50)): Datos personales.
- **`Telefono`**, **`Correo`**, **`Domicilio`**, **`Cuil`**, **`Ocupacion`** (varchar).
- **`IdGarante`** (FK -> Garantes.IdGarante, Nullable): Garante o aval del deudor.
- **`IdPrestamista`** (FK -> Prestamistas.Id): Identificador del inquilino propietario del cliente.
- **`EsActivo`** (bit): Indicador de borrado lógico.

### 💰 `Prestamos` (Operaciones de Crédito)
- **`IdPrestamo`** (PK, int, Identity): Número de operación único.
- **`DniPrestatario`** (FK -> Prestatarios.Dni).
- **`IdPrestamista`** (FK -> Prestamistas.Id): Tenant propietario.
- **`MontoOtorgado`** (decimal(12,2)): Capital original desembolsado.
- **`SaldoRestante`** (decimal(12,2)): Saldo exigible actual.
- **`TasaInteres`** (decimal(5,2)): Tasa pactada.
- **`TasaMoraDiaria`** (decimal(5,2)): Tasa punitoria diaria específica del crédito.
- **`DiasGracia`** (int): Días de gracia antes de devengar mora.
- **`CantidadCtas`** (int): Plazo en número de cuotas.
- **`FrecuenciaPago`** (int): `1 = Mensual`, `2 = Quincenal`, `3 = Semanal`, `4 = Diario`.
- **`IdSistAmortizacion`** (FK -> SistAmortizacion): `1 = Francés`, `2 = Alemán`, `3 = Americano`, `4 = Directo`.
- **`IdEstado`** (FK -> EstadosPrestamo): `1 = Activo`, `2 = Finalizado`, `3 = Eliminado`, `4 = Archivado`, `5 = Refinanciado`.
- **`FechaOtorgamiento`**, **`Fec1erVto`**, **`FechaFinEstimada`** (date).
- **`Moneda`** (varchar(10)): `ARS`, `USD`, `EUR`, `COP`, `MXN`, `CLP`, `PEN`.
- **`GastosAdministrativos`**, **`SeguroVida`** (decimal(12,2)): Costos de originación deducibles.
- **`HashContrato`** (nvarchar(100)): Hash SHA-256 de integridad del pagaré y contrato.

### 📅 `Cuotas` (Cronograma de Vencimientos)
- **`IdCuota`** (PK, int, Identity).
- **`IdPrestamo`** (FK -> Prestamos.IdPrestamo).
- **`NroCuota`** (int): Número ordinal (1, 2, ... N).
- **`FecVto`** (date): Fecha de vencimiento exigible.
- **`Monto`** (decimal(12,2)): Cuota pura total (Capital + Interés).
- **`Interes`** (decimal(12,2)): Componente de interés compensatorio de la cuota.
- **`SaldoPendiente`** (decimal(12,2)): Monto impago restante de esta cuota.
- **`IdEstado`** (FK -> EstadosCuota): `1 = Pendiente`, `2 = Saldada`, `3 = Vencida`, `4 = Reprogramada`.

### 💳 `Pagos` (Transacciones de Cobranza)
- **`IdPago`** (PK, int, Identity).
- **`IdCuota`** (FK -> Cuotas.IdCuota).
- **`Monto`** (decimal(12,2)): Total efectivamente abonado por el cliente.
- **`MontoMora`** (decimal(12,2)): Porción imputada a punitorios de mora.
- **`MontoInteres`** (decimal(12,2)): Porción imputada a interés de la cuota.
- **`MontoCapital`** (decimal(12,2)): Porción imputada a reducción de capital.
- **`FecPago`** (date): Fecha de asentamiento del cobro.
- **`IdMedioPago`** (FK -> MediosDePago): `1 = Efectivo`, `2 = Transferencia`, `3 = MercadoPago`, `4 = Tarjeta Débito`.
- **`Estado`** (varchar(20)): `Aprobado`, `Anulado`, `EnProceso`.
- **`IdUsuarioCobrador`** (int): ID del cobrador u operador que procesó la transacción.
- **`HashComprobante`** (nvarchar(100)): Sello criptográfico para verificación pública QR (`/verify/:idPago`).

### 💼 `CajaMovimientos`, `CierresCajas` & `EntregasBoveda` (Tesorería)
- **`CajaMovimientos`**: Registro de todo flujo dinerario (`Ingreso`, `Egreso`, `Refinanciacion`) vinculado a cobros, desembolsos o transferencias.
- **`CierresCajas`**: Arqueo formal de fin de jornada con comparación entre `SaldoTeoricoSistema` y `SaldoFisicoDeclarado`, registrando `Diferencia` (faltante/sobrante).
- **`EntregasBoveda`**: Transferencias formales de efectivo entre cajas de cobradores y la bóveda/caja fuerte central con doble firma táctil digital y número de acta.

---

## 3. Políticas Multi-Tenancy y Disaster Recovery

### Aislamiento de Datos
1. Todas las tablas maestras y transaccionales poseen la columna `IdPrestamista` (Tenant ID).
2. Se implementa en Entity Framework Core el filtro global de consulta y validación en cada servicio:
```csharp
modelBuilder.Entity<Prestamo>()
    .HasQueryFilter(p => p.IdPrestamista == _currentUserService.TenantId);
```
3. Ninguna consulta SQL o LINQ puede acceder a datos de otro inquilino, garantizando confidencialidad absoluta en entornos multi-empresa.

### Arquitectura de Respaldo y Restauración (Disaster Recovery)
- **Exportación Snapshot:** Endpoint `GET /api/backup/export` genera un volcado JSON estructurado con metadatos de versión, checksum y sanitización de datos sensibles.
- **Restauración Transaccional:** Endpoint `POST /api/backup/restore` procesa el volcado en un bloque `IsolationLevel.Serializable` garantizando atomicidad y rollback total ante cualquier falla de integridad referencial.
