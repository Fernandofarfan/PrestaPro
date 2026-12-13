# 🚢 DevOps, Despliegue en Producción y Mantenimiento

> **PrestaPro Production Deployment & Operations Guide**  
> Guía paso a paso para desplegar PrestaPro en servidores VPS Linux (Ubuntu / Debian / AlmaLinux) o plataformas cloud utilizando Docker Compose, PostgreSQL 16 y Nginx con SSL.

---

## 1. Arquitectura de Despliegue con Docker

```mermaid
graph TD
    User([Navegador / Dispositivo Cobrador]) -->|HTTPS:443| Nginx[Nginx Reverse Proxy / SSL Certbot]
    Nginx -->|Rutas / | FrontCont[Frontend SPA Container (Nginx:80)]
    Nginx -->|Rutas /api/ | APICont[Backend .NET 10 API Container:5000]
    APICont --> PostgresCont[(PostgreSQL 16 Database)]
    APICont --> UploadsVol[(Volumen /app/Uploads - Legajos y Pagarés)]
```

---

## 2. Variables de Entorno de Producción (`.env`)

Copiá `.env.example` (raíz del repositorio) a `.env` y completá los secretos. `docker-compose.prod.yml` se niega a arrancar si faltan `POSTGRES_PASSWORD` o `JWT_KEY`.

```ini
# Base de Datos PostgreSQL
POSTGRES_USER=prestapro_admin
POSTGRES_PASSWORD=<contraseña-aleatoria>
POSTGRES_DB=prestapro_production

# Autenticación: clave aleatoria propia de al menos 32 caracteres (openssl rand -base64 48).
# Fuera de Development la API NO arranca si falta o si se usa la clave de desarrollo de appsettings.json.
JWT_KEY=<clave-aleatoria>
JWT_ISSUER=PrestaPro
JWT_AUDIENCE=PrestaProFront
FRONTEND_URL=https://prestapro.tudominio.com

# Modo demo (por defecto: true sólo en Development). Siembra las cuentas demo/admin con contraseñas
# públicas y muestra el OTP del portal en pantalla: NUNCA habilitarlo con datos reales.
DEMO_MODE=false

# Webhook de pagos: secreto HMAC-SHA256. Sin él, POST /api/checkout/webhook responde 503.
PAYMENTS_WEBHOOK_SECRET=<secreto-compartido-con-la-pasarela>

# Cuenta de plataforma con rol SuperAdmin (opcional; se crea o promueve al iniciar la API)
SUPERADMIN_USER=
SUPERADMIN_PASSWORD=
SUPERADMIN_EMAIL=

# Período de prueba para altas self-service (SaaS): días de trial antes de que la
# empresa pase a modo solo lectura. 0 lo desactiva: usar en instalaciones
# on-premise o licenciadas, donde el plan lo asigna el SuperAdmin.
SaaS_TRIAL_DAYS=14

# SMTP (recuperación de contraseña y envío de códigos OTP del portal de clientes)
EMAIL_PASSWORD=

# Almacenamiento MinIO / S3 (Opcional)
STORAGE_PROVIDER=Local
# STORAGE_PROVIDER=S3
```

### Ciclo de suscripción SaaS

- **Alta self-service:** toda empresa registrada desde `/register` inicia en plan `Starter` con estado `Prueba` por `SaaS_TRIAL_DAYS` días (14 por defecto) y sesión inmediata.
- **Vencimiento automático:** al expirar la prueba, el middleware de suscripción la pasa a `Vencido` en el primer request posterior. En `Vencido` la API responde 403 a toda operación de escritura (`SUSCRIPCION_VENCIDA`) pero permite consultar, exportar y actualizar el perfil (`/api/lenders/me`): modo solo lectura.
- **Suspensión:** el SuperAdmin puede suspender una empresa (`Suspendido`); queda bloqueada por completo, incluido el login.
- **Plan y límites:** los límites de créditos activos por plan (Starter 50 / Profesional 300 / Enterprise ilimitado) se aplican al crear préstamos. El SuperAdmin gestiona plan, estado y vencimiento desde el panel `/superadmin` o `PUT /api/superadmin/tenants/plan`.
- **On-premise / licencia:** definir `SaaS_TRIAL_DAYS=0` para que las empresas queden `Activo` sin vencimiento y asignar el plan manualmente desde el panel SuperAdmin.

### Firma del webhook de pagos

La pasarela debe enviar la cabecera `X-Signature: sha256=<hex>` calculada como `HMAC-SHA256(PAYMENTS_WEBHOOK_SECRET, cuerpo_crudo)`. Las notificaciones repetidas con la misma `externalReference` se ignoran (idempotencia) y los montos parciales no saldan la cuota completa.

### Detrás de un proxy inverso

`ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` (ya incluido en `docker-compose.prod.yml`) hace que la API use la IP real del cliente para el rate limiting. Habilitalo sólo si la API no está expuesta directamente a Internet.

---

## 3. Puesta en Marcha en el Servidor VPS

```bash
# 1. Clonar el repositorio en el servidor
git clone https://github.com/tu-organizacion/PrestaPro.git /opt/prestapro
cd /opt/prestapro

# 2. Configurar variables de entorno
cp .env.example .env
nano .env

# 3. Levantar los contenedores en segundo plano
docker compose -f docker-compose.prod.yml up -d --build

# 4. Verificar estado y logs de los servicios
docker compose -f docker-compose.prod.yml ps
docker compose -f docker-compose.prod.yml logs -f api
```

---

## 4. Endpoints de Diagnóstico y Salud en Vivo

PrestaPro incluye endpoints de monitoreo en tiempo real:

- **Healthcheck General:** `GET /health` -> Devuelve HTTP 200 `Healthy` si la base de datos y los servicios están operativos.
- **Telemetría de Sistema:** `GET /api/system/status` -> Devuelve información de memoria asignada, proveedor de base de datos y hora UTC.
- **Resumen de Backups:** `GET /api/backup/summary` -> Diagnóstico del volumen de registros por entidad.

---

## 5. Respaldos y Restauración de Base de Datos

### A. Desde la Interfaz Web (1-Clic):
- Administradores pueden ir a **Configuración > Copias de Seguridad** y descargar o restaurar snapshots en formato JSON estructurado.

### B. Desde la Línea de Comandos (PostgreSQL Nativo):
```bash
# 1. Ejecutar copia de seguridad en caliente
docker exec -t prestapro_db pg_dump -U prestapro_admin prestapro_production > /backups/prestapro_$(date +%Y%m%d_%H%M%S).sql

# 2. Restaurar snapshot SQL
cat /backups/prestapro_backup.sql | docker exec -i prestapro_db psql -U prestapro_admin -d prestapro_production
```
