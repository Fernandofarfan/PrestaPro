# PrestaPro - Sistema Integral de Gestión de Créditos, Tesorería y Cobranzas

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=.net&logoColor=white)
![React](https://img.shields.io/badge/React-18-61DAFB?style=for-the-badge&logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-5.0-3178C6?style=for-the-badge&logo=typescript&logoColor=white)
![Tailwind CSS](https://img.shields.io/badge/Tailwind_CSS-38B2AC?style=for-the-badge&logo=tailwind-css&logoColor=white)
![Database Multi-Engine](https://img.shields.io/badge/Database-Postgres%20%7C%20SQLite%20%7C%20SQLServer-003B57?style=for-the-badge&logo=postgresql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Ready-2496ED?style=for-the-badge&logo=docker&logoColor=white)

> **PrestaPro Enterprise** es una plataforma financiera integral diseñada para empresas de crédito, mutuales, cooperativas y prestamistas profesionales que buscan automatizar y escalar sus operaciones crediticias, control de caja, rutas de cobranza móvil y scoring de deudores.

---

## 📚 Centro de Documentación Técnica y Comercial

Toda la documentación técnica profunda, auditorías y guías de negocio se encuentran centralizadas en el directorio **[`docs/`](./docs/INDEX.md)**:

- 📋 **[Auditoría Técnica Integral y Certificación 2026](./docs/AUDITORIA_INTEGRAL_2026.md)**: Diagnóstico integral y roadmap de salida a producción.
- 🗄️ **[Arquitectura y Modelo de Base de Datos](./docs/ARQUITECTURA_Y_BASE_DE_DATOS.md)**: Esquema relacional, multi-tenancy, índices, tablas y Disaster Recovery.
- 📈 **[Motor Financiero y Cascada de Cobranzas](./docs/MOTOR_FINANCIERO_Y_COBRANZAS.md)**: Fórmulas matemáticas, amortizaciones (Francés, Alemán, Americano, Directo), cálculo de mora y arqueo de caja.
- 💼 **[Guía Comercial, Planes SaaS y Matriz de Roles](./docs/GUIA_COMERCIAL_Y_SAAS.md)**: Modelo de negocio, planes de suscripción y permisos por rol.
- 🚢 **[DevOps y Despliegue en Producción](./docs/DEV_OPS_Y_DESPLIEGUE.md)**: Configuración de Docker Compose, PostgreSQL 16, Nginx y variables de entorno.
- 🚀 **[Walkthrough de Optimización 2026](./docs/WALKTHROUGH_OPTIMIZACION_2026.md)**: Registro histórico de optimizaciones y certificaciones.

---

## ✨ Características Principales

### 📊 Dashboard Ejecutivo & Aging de Cartera en Tiempo Real
- **KPIs Financieros:** Capital colocado, cobrado, morosidad activa y proyecciones de flujo de fondos.
- **Análisis de Antigüedad de Deuda (Aging de Cartera):** Segmentación por tramos de mora (0-30 días, 31-60 días, 61-90 días, +90 días).
- **Próximos Vencimientos:** Lista de cobros inminentes con alertas y acciones directas.

### 💰 Motor de Préstamos Multi-Frecuencia & Multi-Amortización
- **Frecuencias de Cobro:** Diario, Semanal, Quincenal y Mensual.
- **Sistemas de Amortización:** Sistema Francés, Alemán, Americano y Tasa Fija Directa.
- **Simulador Interactivo:** Cálculo instantáneo de cronogramas y opción de compartir simulación por WhatsApp.
- **Cancelación Anticipada (Payoff):** Bonificación total de intereses no devengados con comprobante de libre deuda.
- **Refinanciación de Deuda:** Consolidación de cuotas vencidas y mora en nuevos planes con quitas acordadas.
- **Multi-Moneda:** Soporte para préstamos en ARS, USD, EUR, COP, MXN, CLP y PEN.

### 🛵 Hoja de Ruta Móvil para Cobradores en Calle (`/cobranzas-ruta`)
- **PWA Nativa:** Aplicación web progresiva instalable en teléfonos Android e iOS con Service Worker.
- **Cobro Express con Auto-Sync:** Registro de cobros en 2 toques con cálculo automático de mora.
- **Motor Offline con IndexedDB:** Permite registrar cobros en zonas rurales sin cobertura 4G y se sincroniza automáticamente al recuperar señal.
- **Geolocalización GPS:** Registro de coordenadas exactas del cobro para auditoría de rutas.
- **Impresión Térmica Bluetooth (ESC/POS):** Emisión de comprobantes físicos en impresoras portátiles de 58mm y 80mm.

### 💼 Tesorería, Arqueo de Caja y Control de Bóveda (`/caja`)
- **Saldos en Vivo:** Arqueo en tiempo real de Efectivo en Caja, Billeteras Virtuales y Cuentas Bancarias.
- **Arqueo y Cierre Diario:** Comparación entre saldo físico contado y saldo del sistema con registro de faltantes/sobrantes.
- **Actas de Entrega a Bóveda con Firma Táctil:** Traspaso formal de fondos con firma digital en pantalla (cobrador y supervisor) y hash SHA-256 en PDF.

### 🛡️ Disaster Recovery 1-Clic & Marca Blanca
- **Copia de Respaldo y Restauración Transaccional:** Exportación y restauración completa de la base de datos de la empresa en formato JSON estructurado bajo `IsolationLevel.Serializable`.
- **Marca Blanca (White-Label):** Logotipo corporativo, colores, pie de recibo térmico y términos legales configurables.
- **Estado de Cuenta Consolidado:** Emisión en 1 clic de extractos financieros en PDF y CSV.
- **Clientes Multi-Empresa:** un mismo DNI puede operar con varias financieras de la plataforma; cada empresa ve solo sus datos y documentos, y el cliente consulta en el portal todos sus créditos con un único código de verificación.

### 💼 Modelo SaaS & Período de Prueba
- **Landing pública y registro self-service:** la raíz (`/`) presenta el producto y los planes; el registro crea la cuenta e inicia sesión directo con **14 días de prueba** en plan Starter (`SaaS_TRIAL_DAYS`, `0` lo desactiva para on-premise/licencias).
- **Ciclo de suscripción:** al vencer la prueba la empresa pasa automáticamente a modo solo lectura (consulta y exporta, pero no registra operaciones); el SuperAdmin gestiona plan, estado y vencimiento desde `/superadmin`. Suspender bloquea también el login.

---

## 🔑 Credenciales de Acceso Local (Demo / Admin)

| Usuario | Contraseña | Rol | Descripción |
| :--- | :--- | :--- | :--- |
| **`admin`** | **`Password123!`** | Administrador | Acceso total a la plataforma |
| **`demo`** | **`Password123!`** | Operador Demo | Modo demostración para pruebas |

> Estas cuentas se crean **solo en modo demo** (`DEMO_MODE=true`, activo por defecto en el entorno `Development`). En producción no se siembran usuarios con contraseñas conocidas: la cuenta de plataforma con rol `SuperAdmin` se define con `SUPERADMIN_USER` y `SUPERADMIN_PASSWORD`. En modo demo, el código OTP del portal de clientes se muestra en pantalla para facilitar las pruebas.

---

## 🚀 Puesta en Marcha Rápida (Entorno Local)

### 1️⃣ Iniciar el Backend API (.NET 10)
```bash
cd PrestaPro-API
$env:DB_PROVIDER="Sqlite"; dotnet run --urls "http://localhost:5134"
```
*La API iniciará en `http://localhost:5134` y creará/sembrará automáticamente la base de datos local.*

### 2️⃣ Iniciar el Frontend (React + Vite)
```bash
cd PrestaPro-Front
npm install
npm run dev -- --port 5173
```
*Accede en tu navegador a `http://localhost:5173/login`.*
*Requiere Node.js 20.19+ o 22.12+ (Vite 7); el CI y el Dockerfile usan Node 24 LTS.*

### 3️⃣ Ejecutar Pruebas Automatizadas
```bash
dotnet test PrestaPro-API.Tests/PrestaPro.Tests.csproj
```
*Las pruebas de integración con PostgreSQL se ejecutan si `PRESTAPRO_TEST_POSTGRES` contiene una cadena de conexión (por ejemplo `Host=localhost;Port=5432;Username=postgres;Password=postgres`); en el CI corren contra un servicio `postgres:16`.*

### 4️⃣ Despliegue en Producción
Copiá `.env.example` a `.env`, completá `POSTGRES_PASSWORD` y `JWT_KEY` (obligatorios) y ejecutá `docker compose -f docker-compose.prod.yml up -d --build`. Ver [DevOps y Despliegue](./docs/DEV_OPS_Y_DESPLIEGUE.md) para el resto de variables (`DEMO_MODE`, `PAYMENTS_WEBHOOK_SECRET`, `SUPERADMIN_*`).

---

## 📂 Estructura del Repositorio

```
PrestaPro/
├── docs/                   # 📚 Centro de Documentación, Auditorías y Guías de Negocio
├── PrestaPro-API/          # 🧠 Backend (.NET 10 Web API)
│   ├── Controllers/        # Endpoints REST (Caja, Préstamos, Pagos, Backup, Export, Webhooks)
│   ├── Services/           # Lógica financiera, amortizaciones, cobranzas y tesorería
│   ├── Models/             # Entidades de Dominio (Entity Framework Core)
│   ├── DTOs/               # Data Transfer Objects
│   ├── Security/           # Autenticación JWT, Rate Limiting y PasswordHasher
│   └── Data/               # Inicializadores y seeders de base de datos
│
├── PrestaPro-Front/        # 🎨 Frontend (React 18 + TypeScript + Vite + Tailwind)
│   ├── src/
│   │   ├── components/     # Modales de pago, formularios, tablas, widgets KPI
│   │   ├── pages/          # Dashboard, Caja, Préstamos, Ruta de Cobranza, Settings
│   │   ├── services/       # Conectores Axios hacia la API y almacenamiento offline
│   │   └── utils/          # Generadores PDF (Contratos, Pagarés, Recibos) e Impresión Térmica
│
├── PrestaPro-API.Tests/    # 🧪 Pruebas Unitarias Automatizadas (xUnit - 99 Tests)
└── docker-compose.prod.yml # 🐳 Orquestación de Contenedores para Producción
```

---

© 2026 PrestaPro Enterprise. Todos los derechos reservados.
