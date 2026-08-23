# 🚢 DevOps, Despliegue en Producción y Mantenimiento

> **PrestaPro Production Deployment & Operations Guide**  
> Guía paso a paso para desplegar PrestaPro en servidores VPS Linux (Ubuntu / Debian) utilizando Docker Compose, PostgreSQL 16 y Nginx con SSL.

---

## 1. Arquitectura de Despliegue con Docker

```mermaid
graph TD
    User([Navegador / Dispositivo Cobrador]) -->|HTTPS:443| Nginx[Nginx Reverse Proxy / SSL]
    Nginx -->|Rutas / | FrontCont[Frontend SPA Container (Nginx:80)]
    Nginx -->|Rutas /api/ | APICont[Backend .NET 10 API Container:5000]
    APICont --> PostgresCont[(PostgreSQL 16 Database)]
    APICont --> RedisCont[(Redis Cache / Queue)]
    APICont --> UploadsVol[(Volumen /app/Uploads - Legajos)]
```

---

## 2. Variables de Entorno de Producción (`.env`)

Crea un archivo `.env` en la raíz del servidor:

```ini
# Base de Datos PostgreSQL
POSTGRES_USER=prestapro_admin
POSTGRES_PASSWORD=TuPasswordSuperSegura2026!
POSTGRES_DB=prestapro_production

# Backend .NET 10 API
ASPNETCORE_ENVIRONMENT=Production
DB_PROVIDER=Postgres
DATABASE_URL=Host=postgres_db;Port=5432;Database=prestapro_production;Username=prestapro_admin;Password=TuPasswordSuperSegura2026!
JWT_KEY=Clave-Ultra-Secreta-De-Produccion-Minimo-32-Caracteres-2026-X
JWT_ISSUER=PrestaProAPI
JWT_AUDIENCE=PrestaProApp
FRONTEND_URL=https://prestapro.tudominio.com

# Almacenamiento MinIO / S3 (Opcional)
MINIO_ENDPOINT=minio:9000
MINIO_ACCESS_KEY=prestapro_minio_key
MINIO_SECRET_KEY=prestapro_minio_secret
```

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

## 4. Respaldos y Restauración de Base de Datos

### Backup Diario Automatizado de PostgreSQL:
```bash
# Ejecutar copia de seguridad en caliente
docker exec -t prestapro_db pg_dump -U prestapro_admin prestapro_production > /backups/prestapro_$(date +%Y%m%d_%H%M%S).sql
```

### Restauración de Base de Datos:
```bash
# Restaurar snapshot
cat /backups/prestapro_backup.sql | docker exec -i prestapro_db psql -U prestapro_admin -d prestapro_production
```
