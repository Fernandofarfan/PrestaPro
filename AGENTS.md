# AGENTS.md

## Verificación (lo mismo que ejecuta `.github/workflows/ci.yml`)

Backend (.NET 10):
- `dotnet build PrestaPro-API.Tests/PrestaPro.Tests.csproj`
- `dotnet test PrestaPro-API.Tests/PrestaPro.Tests.csproj`

Frontend (desde `PrestaPro-Front/`):
- `npm ci`
- `npm run lint` (ESLint con `--max-warnings 0`)
- `npx tsc --noEmit`
- `npm run build`

## Ejecutar localmente

- API: `cd PrestaPro-API && dotnet run` (perfil `http`, entorno Development, puerto 5134, SQLite `prestapro.db`, siembra datos demo).
  Para no tocar la base local usar `DATABASE_URL="Data Source=<ruta-temporal>.db"`.
- Front: `cd PrestaPro-Front && npm run dev` (en modo dev apunta a `http://<host>:5134/api`).
- Credenciales demo (solo con `DEMO_MODE=true`, por defecto en Development): `demo` / `Password123!` y `admin` / `Password123!`.

## Particularidades

- Los tests usan EF Core InMemory, que no valida claves foráneas: para flujos que escriben varias entidades
  relacionadas usar SQLite en memoria (ver `FinancialEngineTests.CrearEscenarioSqliteAsync`).
- No hay migraciones EF: el esquema se crea con `EnsureCreated()` y, en bases existentes, `Data/SchemaSynchronizer`
  agrega al arrancar las tablas, columnas e índices faltantes (sólo cambios aditivos, en SQLite, PostgreSQL y SQL Server).
  Renombrar o eliminar columnas requiere un script manual.
- Multi-tenant: filtrar siempre por `ICurrentUserService.TenantId` (empresa), nunca por `PrestamistaId` (usuario).
  `Cuotas` y `Pagos` no tienen filtro global de consulta.
- Un mismo DNI puede ser cliente de varias empresas: la clave de `Prestatarios` es `(IdPrestamista, Dni)` y `Prestamos`
  la referencia con FK compuesta. Buscar clientes siempre por empresa + DNI (`FindAsync(empresa, dni)`), nunca solo por DNI.
  Las bases anteriores se convierten al iniciar con `Data/MigracionPrestatariosMultiEmpresa`.
- Portal: cada código OTP habilita solo las empresas cuyo registro del cliente tiene el email al que se envió.
- PostgreSQL: `PostgresIntegrationTests` corre solo si `PRESTAPRO_TEST_POSTGRES` tiene una cadena de conexión sin base
  (el CI la define con un servicio postgres). El contexto activa `Npgsql.EnableLegacyTimestampBehavior`.
- Imputación de cobros: reutilizar `Core/ImputacionFinanciera` (mora → interés → capital, mora pendiente = devengada − cobrada).
- En Production la API exige `JWT_KEY` propia (≥ 32 caracteres); el webhook de pagos requiere `PAYMENTS_WEBHOOK_SECRET`.
- Los archivos del repo mezclan finales de línea CRLF y LF según el archivo: respetar el estilo existente al editar.
