# PrestaPro Frontend SPA

![React](https://img.shields.io/badge/React-18-61DAFB?style=for-the-badge&logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-5.0-3178C6?style=for-the-badge&logo=typescript&logoColor=white)
![Tailwind CSS](https://img.shields.io/badge/Tailwind_CSS-38B2AC?style=for-the-badge&logo=tailwind-css&logoColor=white)
![Vite](https://img.shields.io/badge/Vite-5.0-646CFF?style=for-the-badge&logo=vite&logoColor=white)

> Aplicación web moderna (Single Page Application) para la gestión crediticia, tesorería, cobranzas en calle y portal de clientes de **PrestaPro**.

---

## 🚀 Tecnologías & Herramientas

- **Framework:** React 18 + TypeScript + Vite
- **Estilos:** Tailwind CSS con tokens de diseño personalizados y soporte de temas (Modo Oscuro / Claro)
- **Gestión de Estado y Caching:** `@tanstack/react-query` (TanStack Query v5)
- **Visualización de Datos:** Recharts (KPIs, Vintage Analysis, Aging de Deuda, Flujo de Fondos)
- **Iconografía:** Lucide React
- **Documentos & Exportación:**
  - `jsPDF` + `jspdf-autotable` para generación de Contratos de Mutuo, Pagarés y Recibos Oficiales numerados
  - `xlsx` (SheetJS) para exportación contable a Excel
  - Impresión térmica ESC/POS para impresoras portátiles Bluetooth (58mm / 80mm)
- **Cobranzas Móviles Offline:** Almacenamiento local con cola de sincronización automática y geolocalización GPS.

---

## 🛠️ Puesta en Marcha

### Instalación de dependencias:
```bash
npm install
```

### Ejecutar en entorno de desarrollo:
```bash
npm run dev -- --port 5173
```

### Compilar para producción:
```bash
npm run build
```

---

## 📂 Estructura de Carpetas

```
PrestaPro-Front/src/
├── assets/          # Recursos estáticos (logos, iconos)
├── components/      # Componentes UI reutilizables
│   ├── borrowers/   # Formularios y visualización de clientes
│   ├── caja/        # Arqueos, actas de entrega a bóveda y movimientos
│   ├── dashboard/   # Widgets de KPIs, gráficos de flujo y mora
│   ├── documents/   # Visor de legajos y subida de archivos
│   ├── layout/      # Barra de navegación, sidebar y paleta de comandos
│   ├── loans/       # Simuladores, calculadoras y firmas digitales
│   ├── payments/    # Modales de cobro, conciliación y pagos en cascada
│   └── ui/          # Modales, botones, insignias de estado y tooltips
├── context/         # Contextos de React (AuthContext, ThemeContext, ToastContext)
├── hooks/           # Custom Hooks de React
├── lib/             # Cliente HTTP Axios configurado con interceptores de Token e Idempotencia
├── pages/           # Vistas principales de la aplicación
├── services/        # Clientes de API para cada módulo del backend
├── types/           # Tipos de datos e interfaces TypeScript
└── utils/           # Generadores de PDF, Excel, formato de moneda e impresión térmica
```

---

Para más detalles sobre la arquitectura del sistema y el backend, consulta la [Documentación Central](../docs/INDEX.md).
