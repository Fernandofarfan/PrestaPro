# 📚 Centro de Documentación Técnica y Comercial de PrestaPro

> **PrestaPro v2.0 Enterprise Financial Engine**  
> Este directorio contiene la documentación viva, auditorías técnicas, diagramas de arquitectura, especificaciones de base de datos y guías de negocio.  
> **Nota de mantenimiento:** Cada vez que se realicen auditorías, refactorizaciones o agregado de módulos, este directorio debe mantenerse sincronizado.

---

## 🗺️ Mapa de Documentación

| Documento | Descripción | Audiencia / Uso |
| :--- | :--- | :--- |
| **[AUDITORIA_INTEGRAL_2026.md](./AUDITORIA_INTEGRAL_2026.md)** | Diagnóstico exhaustivo de Backend, Frontend, DB, Seguridad y Certificación al 1000%. | Arquitectos, Desarrolladores, Inversionistas |
| **[ARQUITECTURA_Y_BASE_DE_DATOS.md](./ARQUITECTURA_Y_BASE_DE_DATOS.md)** | Esquema relacional, aislamiento multi-tenant, índices, entidades y Disaster Recovery. | Backend & DBAs |
| **[MOTOR_FINANCIERO_Y_COBRANZAS.md](./MOTOR_FINANCIERO_Y_COBRANZAS.md)** | Fórmulas de amortización, cascada de cobro, punitorios de mora, liquidación y arqueo. | Desarrolladores & Contadores |
| **[GUIA_COMERCIAL_Y_SAAS.md](./GUIA_COMERCIAL_Y_SAAS.md)** | Modelo de venta, suscripciones SaaS, WhatsApp API, pasarelas de pago y RBAC. | Product Owners & Ventas B2B |
| **[DEV_OPS_Y_DESPLIEGUE.md](./DEV_OPS_Y_DESPLIEGUE.md)** | Guía de despliegue con Docker Compose (PostgreSQL 16, .NET 10, Nginx con SSL). | DevOps & Infraestructura |
| **[WALKTHROUGH_OPTIMIZACION_2026.md](./WALKTHROUGH_OPTIMIZACION_2026.md)** | Registro histórico de optimizaciones y validaciones ejecutadas. | Control de Calidad & QA |

---

## 🏗️ Resumen del Stack Tecnológico

```
PrestaPro Platform
├── Backend API (.NET 10 C# Web API)
│   ├── Entity Framework Core 10 (Soporte SQLite / PostgreSQL / SQL Server)
│   ├── JWT Bearer Authentication + PBKDF2 Password Hashing + Refresh Tokens
│   ├── Background Hosted Services (CuotasBackgroundWorker cada 1h)
│   ├── Idempotency Middleware & Rate Limiting
│   └── Disaster Recovery (Exportación y Restauración Transaccional)
│
├── Frontend SPA (React 18 + TypeScript + Vite)
│   ├── Tailwind CSS + Vanilla CSS Tokens + Modo Oscuro / Claro
│   ├── TanStack Query (React Query) + Axios Interceptors
│   ├── PWA Offline con IndexedDB y Service Worker
│   ├── Generadores PDF (jsPDF + AutoTable), Excel (SheetJS/xlsx) y ESC/POS Térmico
│   └── Personalización de Marca Blanca (Logo, Colores y Textos Legales)
│
└── Base de Datos & Infraestructura
    ├── Multi-Engine: SQLite (Dev/Local) / PostgreSQL 16 (Producción)
    ├── Docker Compose Multi-Contenedor (API + Frontend + Postgres)
    └── Almacenamiento de Legajos: LocalStorage / MinIO S3 Compatible
```

---

© 2026 PrestaPro Enterprise. Todos los derechos reservados.
