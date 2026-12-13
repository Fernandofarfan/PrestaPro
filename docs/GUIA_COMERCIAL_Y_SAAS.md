# 💼 Guía Comercial, Modelo SaaS y Venta Institucional

> **PrestaPro Commercial & Enterprise Go-To-Market Guide**  
> Estrategia para empaquetar, licenciar y comercializar PrestaPro como software SaaS en la nube o despliegue On-Premise a financieras, mutuales y prestamistas profesionales.

---

## 1. Planes de Suscripción y Monetización (SaaS B2B)

| Plan | Destinado a | Límite de Créditos Activos | Usuarios / Sucursales | Características Incluidas |
| :--- | :--- | :--- | :--- | :--- |
| **Starter / Emprendedor** | Prestamistas individuales | Hasta 50 créditos | 1 usuario / 1 sucursal | Simulador, Recibos PDF, Control de Caja, Contratos y Pagarés. |
| **Profesional** | Financieras medianas | Hasta 300 créditos | 5 cobradores / 2 sucursales | Hoja de ruta móvil PWA Offline, Impresión térmica Bluetooth, WhatsApp en 1 clic, Aging de cartera, Scoring BCRA. |
| **Enterprise / Corporativo** | Mutuales y Cooperativas | Ilimitado | Usuarios y Sucursales ilimitadas | Multi-sucursal, Control de Bóveda con firma digital, API Webhooks, Disaster Recovery 1-Clic, Marca Blanca completa, Soporte SLA. |

> **Precios de referencia (ajustables en `src/pages/Landing.tsx`):** Starter US$19/mes, Profesional US$49/mes, Enterprise a convenir. Descuento del 15% en pago anual.

### Ciclo de vida de la suscripción (implementado)

1. **Prueba:** el alta desde la web pública inicia 14 días de prueba en plan Starter con inicio de sesión inmediato (`SaaS_TRIAL_DAYS` configurable; `0` lo desactiva para instalaciones on-premise).
2. **Vencido:** al terminar la prueba el sistema pasa automáticamente a modo solo lectura (la empresa puede consultar y exportar sus datos, pero no registrar operaciones nuevas).
3. **Activo:** el SuperAdmin activa el plan pago desde el panel de tenants y la empresa recupera la escritura total.
4. **Suspendido:** bloqueo completo, incluido el inicio de sesión.

La landing pública (`/`) presenta el producto, los planes y las herramientas públicas (simulador, portal del cliente, verificación de recibos) y es el punto de entrada para el registro self-service.

---

## 2. Modalidades de Venta y Licenciamiento

### ☁️ Opción A: Suscripción SaaS en la Nube (Recurrencia Mensual)
- **Cobro Recurrente:** Mensual o anual con descuento del 15%.
- **Infraestructura:** Alojada en servidores de alta disponibilidad con backups automáticos diarios a S3/MinIO.
- **Onboarding:** Creación instantánea de cuenta en minutos.

### 🏢 Opción B: Licencia On-Premise / Servidor Propio (Llave en Mano)
- **Venta de Licencia:** Pago único de instalación + abono mensual de soporte y actualizaciones.
- **Despliegue:** Docker Compose en el servidor privado o VPS del cliente con PostgreSQL 16 y Nginx con SSL.
- **Propiedad de los Datos:** Base de datos 100% aislada bajo control del cliente.

---

## 3. Matriz de Roles y Permisos (RBAC)

```
┌───────────────────────────┬────────────┬────────────┬───────────┬──────────┬───────────┐
│ Módulo / Acción           │ SuperAdmin │ Admin/Dueño│ Supervisor│  Cajero  │ Cobrador  │
├───────────────────────────┼────────────┼────────────┼───────────┼──────────┼───────────┤
│ Alta y Control de Tenants │    [X]     │     -      │     -     │    -     │     -     │
│ Configurar Tasas y Marca  │     -      │    [X]     │     -     │    -     │     -     │
│ Crear/Refinanciar Créditos│     -      │    [X]     │    [X]    │   [X]    │     -     │
│ Cobro en Ruta / Express   │     -      │    [X]     │    [X]    │   [X]    │    [X]    │
│ Arqueo y Cierre de Caja   │     -      │    [X]     │    [X]    │   [X]    │     -     │
│ Transferencia a Bóveda    │     -      │    [X]     │    [X]    │    -     │     -     │
│ Anular / Revertir Cobros  │     -      │    [X]     │     -     │    -     │     -     │
│ Exportar / Restaurar DB   │     -      │    [X]     │     -     │    -     │     -     │
│ Auditoría de Logs         │    [X]     │    [X]     │    [X]    │    -     │     -     │
└───────────────────────────┴────────────┴────────────┴───────────┴──────────┴───────────┘
```

---

## 4. Argumentario de Venta para Clientes (Key Selling Points)

1. **Blindaje de Caja y Cero Desvíos de Fondos:** Arqueo ciego con detección de diferencias y actas de traspaso a bóveda con firma táctil digital y hash SHA-256.
2. **Cobranzas en Calle 100% Offline:** El cobrador opera en zonas sin cobertura 4G y emite comprobantes físicos en impresoras portátiles Bluetooth al instante.
3. **Reducción de Morosidad:** Mensajería WhatsApp con 1 clic para avisos preventivos y cálculo automático de mora diaria con días de gracia configurables.
4. **Respaldo Legal Inmediato:** Pagarés notariales sin protesto y contratos de mutuo con garantes listos para firma física o digital.
5. **Autonomía y Disaster Recovery:** La empresa es dueña de su información y puede exportar o restaurar su base de datos completa cuando lo desee.
