# 📚 Centro de Documentación Técnica y Comercial de PrestaPro

> **PrestaPro v2.0 Enterprise Financial Engine**  
> Este directorio contiene la documentación viva, auditorías técnicas, diagramas de arquitectura, especificaciones de base de datos y guías de negocio.  
> **Nota de mantenimiento:** Cada vez que se realicen auditorías, refactorizaciones o agregado de módulos, este directorio debe mantenerse sincronizado para acelerar el desarrollo y reducir el consumo de tokens.

---

## 🗺️ Mapa de Documentación

| Documento | Descripción | Audiencia / Uso |
| :--- | :--- | :--- |
| **[AUDITORIA_INTEGRAL_2026.md](./AUDITORIA_INTEGRAL_2026.md)** | Diagnóstico exhaustivo de Backend, Frontend, DB, Seguridad y Roadmap de maduración. | Arquitectos, Desarrolladores, Inversionistas |
| **[ARQUITECTURA_Y_BASE_DE_DATOS.md](./ARQUITECTURA_Y_BASE_DE_DATOS.md)** | Esquema relacional, aislamiento multi-tenant, índices, entidades y migraciones. | Backend & DBAs |
| **[MOTOR_FINANCIERO_Y_COBRANZAS.md](./MOTOR_FINANCIERO_Y_COBRANZAS.md)** | Fórmulas de amortización, cascada de cobro, punitorios de mora y arqueo de caja. | Desarrolladores & Contadores |
| **[GUIA_COMERCIAL_Y_SAAS.md](./GUIA_COMERCIAL_Y_SAAS.md)** | Modelo de venta, suscripciones SaaS, WhatsApp API, pasarelas de pago y RBAC. | Product Owners & Ventas B2B |
| **[DEV_OPS_Y_DESPLIEGUE.md](./DEV_OPS_Y_DESPLIEGUE.md)** | Guía de despliegue con Docker Compose (Postgres 16, Redis, .NET 10, Nginx). | DevOps & Infraestructura |

---

## 🏗️ Resumen del Stack Tecnológico

```
PrestaPro Platform
├── Backend API (.NET 10 C# Web API)
│   ├── Entity Framework Core 10 (Soporte SQLite / PostgreSQL / SQL Server)
│   ├── JWT Bearer Authentication + PBKDF2 Password Hashing + Refresh Tokens
│   ├── Background Hosted Services (CuotasBackgroundWorker cada 1h)
│   └── Idempotency Middleware & Rate Limiting
│
├── Frontend SPA (React 18 + TypeScript + Vite)
│   ├── Tailwind CSS + Vanilla CSS Tokens + Modo Oscuro / Claro
│   ├── TanStack Query (React Query) + Axios Interceptors
│   ├── Recharts Data Visualizations + Lucide Icons
│   └── Generadores PDF (jsPDF + AutoTable), Excel (SheetJS/xlsx) y ESC/POS Térmico
│
└── Base de Datos & Infraestructura
    ├── Multi-Engine: SQLite (Dev/Local) / PostgreSQL 16 (Producción)
    ├── Docker Compose Multi-Contenedor (API + Frontend + Postgres + Redis)
    └── Almacenamiento de Legajos: LocalStorage / MinIO S3 Compatible
```

---

## 📌 Guía de Consulta Rápida para la IA / Desarrolladores
1. **Para consultar reglas contables o financieras:** Leer `docs/MOTOR_FINANCIERO_Y_COBRANZAS.md`.
2. **Para verificar tablas, foreign keys y multi-tenancy:** Leer `docs/ARQUITECTURA_Y_BASE_DE_DATOS.md`.
3. **Para revisar el estado de seguridad y tareas pendientes:** Leer `docs/AUDITORIA_INTEGRAL_2026.md`.
4. **Para desplegar en VPS o configurar Docker:** Leer `docs/DEV_OPS_Y_DESPLIEGUE.md`.
