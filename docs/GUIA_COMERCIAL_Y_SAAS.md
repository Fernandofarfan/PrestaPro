# 💼 Guía Comercial, Modelo SaaS y Venta Institucional

> **PrestaPro Commercial & Enterprise Go-To-Market Guide**  
> Estrategia para empaquetar, licenciar y comercializar PrestaPro como software SaaS a financieras, mutuales y prestamistas profesionales.

---

## 1. Planes de Suscripción y Monetización (SaaS B2B)

| Plan | Destinado a | Límite de Créditos Activos | Usuarios / Sucursales | Características Incluidas |
| :--- | :--- | :--- | :--- | :--- |
| **Starter / Micro** | Prestamistas individuales | Hasta 50 créditos | 1 usuario / 1 sucursal | Simulador, Recibos PDF, Control de Caja básico. |
| **Profesional** | Financieras medianas | Hasta 300 créditos | 5 usuarios / 2 sucursales | Hoja de ruta móvil, Impresión térmica Bluetooth, WhatsApp con 1 clic, Aging de cartera. |
| **Enterprise / Corporativo** | Mutuales y Cooperativas | Ilimitado | Usuarios y Sucursales ilimitadas | Multi-sucursal, Control de Bóveda, API Webhooks, Central de Deudores BCRA, Soporte prioritario. |

---

## 2. Matriz de Roles y Permisos (RBAC)

```
┌─────────────────┬────────────┬────────────┬───────────┬──────────┬───────────┐
│ Módulo / Acción │ SuperAdmin │ Admin/Dueño│ Supervisor│  Cajero  │ Cobrador  │
├─────────────────┼────────────┼────────────┼───────────┼──────────┼───────────┤
│ Alta de Inquilinos  [X]      │     -      │     -     │    -     │     -     │
│ Configurar Tasas/Planes -    │    [X]     │     -     │    -     │     -     │
│ Crear/Refinanciar Créditos - │    [X]     │    [X]    │   [X]    │     -     │
│ Cobro en Ruta / Express  -   │    [X]     │    [X]    │   [X]    │    [X]    │
│ Arqueo y Cierre de Caja  -   │    [X]     │    [X]    │   [X]    │     -     │
│ Transferencia a Bóveda   -   │    [X]     │    [X]    │    -     │     -     │
│ Eliminar/Anular Cobros   -   │    [X]     │     -     │    -     │     -     │
│ Auditoría de Logs        -   │    [X]     │    [X]    │    -     │     -     │
└─────────────────┴────────────┴────────────┴───────────┴──────────┴───────────┘
```

---

## 3. Propuesta de Valor para el Cliente Final (Pitch de Venta)

1. **Cero Fugas de Dinero:** Gracias al arqueo de caja con control de diferencias y actas de entrega a bóveda firmadas.
2. **Cobranzas un 40% más Rápidas en Calle:** El cobrador lleva la app en su teléfono, registra cobros sin conexión a internet y entrega tickets impresos al instante por Bluetooth.
3. **Reducción de la Morosidad:** Mensajes automatizados por WhatsApp antes del vencimiento y cálculo dinámico de mora.
4. **Respaldo Legal Completo:** Generación instantánea en PDF de Contratos de Mutuo Dinerario con aval de garantes y Pagarés ejecutables.
