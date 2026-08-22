# PrestaPro - Sistema Integral de Gestión de Créditos y Cobranzas

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=.net&logoColor=white)
![React](https://img.shields.io/badge/React-18-61DAFB?style=for-the-badge&logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-5.0-3178C6?style=for-the-badge&logo=typescript&logoColor=white)
![Tailwind CSS](https://img.shields.io/badge/Tailwind_CSS-38B2AC?style=for-the-badge&logo=tailwind-css&logoColor=white)
![SQLite/SQL Server/Postgres](https://img.shields.io/badge/Database-Multi--Engine-003B57?style=for-the-badge&logo=sqlite&logoColor=white)

> **PrestaPro** es una plataforma SaaS de grado financiero diseñada para prestamistas, mutuales, cooperativas y entidades de crédito que buscan automatizar y escalar sus operaciones crediticias, tesorería y cobranzas.

---

## ✨ Características Principales

### 📊 Dashboard Ejecutivo & Aging de Cartera en Tiempo Real
- **KPIs Financieros:** Capital colocado, cobrado, morosidad activa y proyecciones de flujo de fondos.
- **Análisis de Antigüedad de Deuda (Aging de Cartera):** Segmentación por tramos de mora (0-30 días, 31-60 días, 61-90 días, +90 días).
- **Composición y Tendencias:** Gráficos dinámicos de cartera por estado y evolución mensual.
- **Próximos Vencimientos:** Lista de cobros inminentes con alertas y acciones directas.

### 💰 Motor de Préstamos Multi-Frecuencia
- **Frecuencias de Cobro:** Soporte nativo para cobros **Diarios**, **Semanales**, **Quincenales** y **Mensuales**.
- **Sistemas de Amortización:** Sistema Francés, Alemán, Americano y Tasa Fija Directa.
- **Simulador Interactivo:** Cálculo instantáneo de cuotas y cronogramas con amortización detallada.
- **Multi-Moneda:** Soporte para préstamos en ARS y USD con cotización oficial en tiempo real.

### 💼 Tesorería y Control de Caja en Vivo (`/caja`)
- **Saldos en Vivo:** Arqueo en tiempo real de Efectivo en Caja y Cuentas Bancarias.
- **Flujos Automáticos:** Cada desembolso registra un egreso y cada cobranza genera un ingreso inmediato.
- **Movimientos Manuales:** Registro de aportes de capital, retiros de socios y gastos operativos.
- **Arqueo y Cierre Diario:** Cálculo automático de diferencias entre dinero físico contado y saldo del sistema.
- **Exportación:** Exportación de movimientos y balance a PDF y Excel.

### 📄 Generación de Documentos Legales y WhatsApp
- **Contrato de Mutuo Dinerario (PDF):** Contrato legal formal con cláusulas de mora, amortización, fianza solidaria de garante y firmas.
- **Pagaré a la Orden (PDF):** Documento cambiario formal con aval y pagaré a la vista/vencimiento.
- **Recibo Oficial de Cobro (PDF):** Comprobante numerado (`REC-000XXX`) con membrete, desglose de capital/interés y sello de verificación.
- **Notificación por WhatsApp:** Envío de enlaces de comprobante y estado de cuenta al prestatario con un clic.

### 🔄 Refinanciación y Reestructuración de Deudas
- Consolidación automática de capital pendiente, intereses devengados y punitorios por mora.
- Capacidad de aplicar quitas/descuentos sobre recargos y reprogramar cuotas en un nuevo crédito.

### 🤖 Worker Desatendido de Cuotas y Mora
- `CuotasBackgroundWorker` que evalúa en segundo plano las cuotas vencidas y actualiza estados automáticamente sin intervención manual.

### 🤝 Gestión 360° de Prestatarios y Legajos
- **Perfil Digital:** Datos personales, garantes asociados e historial de préstamos.
- **Score y Central de Deudores BCRA:** Consulta de situación crediticia en tiempo real.
- **Legajo Digital:** Carga y visualización de DNI, recibos de sueldo y contratos con almacenamiento local/MinIO.

---

## 🔑 Credenciales de Acceso Local (Demo / Admin)

| Usuario | Contraseña | Rol |
| :--- | :--- | :--- |
| **`admin`** | **`Password123!`** | Administrador |
| **`demo`** | **`Password123!`** | Operador Demo |

---

## 🛠️ Stack Tecnológico

### Backend 
- **Framework:** .NET 10 (C# Web API)
- **ORM:** Entity Framework Core (Soporta SQLite, SQL Server y PostgreSQL)
- **Seguridad:** Autenticación JWT Bearer + PasswordHasher criptográfico
- **Workers:** Hosted Services en background para actualización de mora

### Frontend 
- **Framework:** React 18 + Vite
- **Lenguaje:** TypeScript
- **Estilos:** Tailwind CSS + Vanilla CSS Tokens
- **Componentes & Gráficos:** Recharts, Lucide Icons, TanStack Query

---

## 🚀 Puesta en Marcha Local

### Prerrequisitos
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) (v18+)

### 1️⃣ Iniciar el Backend API

```bash
cd TuCredito-API
$env:DB_PROVIDER="Sqlite"; dotnet run --urls "http://localhost:5134"
```
*La API iniciará en `http://localhost:5134` y creará/sembrará automáticamente la base de datos local con datos de demostración.*

### 2️⃣ Iniciar el Frontend

```bash
cd TuCredito-Front
npm install
npm run dev -- --port 5173
```
*Accede en tu navegador a `http://localhost:5173/login` con `admin` y `Password123!`.*

---

## 📂 Estructura del Repositorio

```
PrestaPro/
├── TuCredito-API/          # 🧠 Backend (.NET 10 Web API)
│   ├── Controllers/        # Endpoints REST (Caja, Préstamos, Pagos, etc.)
│   ├── Services/           # Lógica financiera, amortizaciones y tesorería
│   ├── Models/             # Entidades de Dominio (EF Core)
│   ├── DTOs/               # Data Transfer Objects
│   ├── Security/           # Autenticación JWT y PasswordHasher
│   └── Data/               # Inicializador y seeders de base de datos
│
├── TuCredito-Front/        # 🎨 Frontend (React + TS + Vite)
│   ├── src/
│   │   ├── components/     # Modales de pago, formularios, tablas, widgets
│   │   ├── pages/          # Dashboard, Caja, Préstamos, Simulador, Settings
│   │   ├── services/       # Conectores Axios hacia la API
│   │   ├── utils/          # Generadores PDF (Contratos, Pagarés, Recibos) y Excel
│   │   └── types/          # Tipos y Enums TypeScript
│
└── TuCredito-API.Tests/    # 🧪 Pruebas Unitarias Automatizadas (xUnit)
```

---

© 2026 PrestaPro Inc. Todos los derechos reservados.
