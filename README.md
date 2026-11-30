# Prueba Técnica — CRUD de Productos (.NET 10 + SQL Server)

[![CI](https://github.com/xjapn03/PruebaTecnica-S-TTECNOLOGY/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/xjapn03/PruebaTecnica-S-TTECNOLOGY/actions/workflows/ci.yml) [![Quality gate status](https://sonarcloud.io/api/project_badges/measure?project=xjapn03_PruebaTecnica-S-TTECNOLOGY&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=xjapn03_PruebaTecnica-S-TTECNOLOGY)

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white) ![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-Minimal_APIs-512BD4?logo=dotnet&logoColor=white) ![EF Core](https://img.shields.io/badge/EF_Core-10-512BD4?logo=dotnet&logoColor=white) ![SQL Server](https://img.shields.io/badge/SQL_Server-2022-CC2927?logo=microsoftsqlserver&logoColor=white) ![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white) ![xUnit](https://img.shields.io/badge/xUnit-125_tests-5E5E5E) ![OpenAPI](https://img.shields.io/badge/OpenAPI-Swagger-85EA2D?logo=swagger&logoColor=black) ![Postman](https://img.shields.io/badge/Postman-Collection-FF6C37?logo=postman&logoColor=white) ![GitHub Actions](https://img.shields.io/badge/CI-GitHub_Actions-2088FF?logo=githubactions&logoColor=white)

API REST para la gestión de productos con eliminación lógica, validaciones de negocio y Swagger.
Implementa el enunciado de la prueba técnica para el perfil **Junior .NET + SQL**.

- **Repositorio:** https://github.com/xjapn03/PruebaTecnica-S-TTECNOLOGY
- **Base de datos:** [`database.sql`](database.sql)
- **Documentación ampliada:** [arquitectura](docs/architecture.md) · [seguridad](docs/requirements/security.md) · [CI/CD](docs/ci-cd.md) · [evidencias](docs/evidence/README.md)

---

## 1. Requisitos

- .NET 10 SDK.
- Docker con Compose v2 (opción recomendada para SQL Server, pruebas de integración y ejecución con un solo comando).
- SQL Server 2022 si se ejecuta sin contenedores.
- `sqlcmd` (mssql-tools18) para la opción local.
- Postman (opcional) para la validación manual.

---

## 2. Base de datos

El archivo `database.sql` es la fuente canónica del esquema: crea la base `PruebaTecnica`, la tabla
`dbo.Productos` y los registros iniciales. Es idempotente.

```sql
CREATE TABLE dbo.Productos
(
    Id INT IDENTITY(1, 1) NOT NULL
        CONSTRAINT PK_Productos PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL,
    Descripcion VARCHAR(500) NULL,
    Precio DECIMAL(18, 2) NOT NULL,
    Stock INT NOT NULL,
    Activo BIT NOT NULL
        CONSTRAINT DF_Productos_Activo DEFAULT (1),
    FechaCreacion DATETIME NOT NULL
        CONSTRAINT DF_Productos_FechaCreacion DEFAULT (GETUTCDATE())
);
```

### Docker (automático)

El servicio `db-init` espera al healthcheck de SQL Server, ejecuta `database.sql` y termina. La API
arranca cuando `db-init` finaliza correctamente.

### Local

```bash
sqlcmd -S localhost,1433 -U sa -P 'TU_SA_PASSWORD' -C -b -i database.sql
sqlcmd -S localhost,1433 -U sa -P 'TU_SA_PASSWORD' -C -b -v APP_PASSWORD='TU_APP_PASSWORD' -i docker/create-app-login.sql
```

El login `pruebatecnica_app` tiene `SELECT`, `INSERT` y `UPDATE` sobre `dbo.Productos` y `DENY DELETE`;
`sa` solo se usa para inicializar. `TrustServerCertificate=True` es una comodidad local: en
producción usa un certificado confiable y `Encrypt=True;TrustServerCertificate=False`.

> El enunciado usa `GETDATE()`. La implementación usa UTC (`GETUTCDATE()` y `DateTime.UtcNow`) para
> evitar ambigüedad horaria; la desviación está registrada en [`docs/requirements/README.md`](docs/requirements/README.md).

---

## 3. Ejecución

### Opción A — Docker Compose

```bash
cp .env.example .env
# Editar .env: MSSQL_SA_PASSWORD, MSSQL_APP_PASSWORD y Security__JwtKey (openssl rand -base64 48)
docker compose up -d --build
```

Servicios:

- `sqlserver`: SQL Server 2022 con volumen persistente y healthcheck.
- `db-init`: espera al healthcheck, ejecuta `database.sql` y termina.
- `api`: arranca cuando `db-init` finaliza correctamente, con usuario no root.

- API: `http://localhost:8080`
- Swagger: `http://localhost:8080/swagger`
- Health check: `http://localhost:8080/health`

Para detener el entorno: `docker compose down`. Para borrar también los datos:
`docker compose down -v`.

SQL Server se publica solo en `127.0.0.1:1433`. Si usas un proxy inverso delante de la API, declara
su IP en `Security__KnownProxies__0` para que `X-Forwarded-For` y `X-Forwarded-Proto` sean confiables.

### Opción B — Local

> Requiere un SQL Server 2022 accesible y `sqlcmd` (mssql-tools18). Aplica el esquema y crea el
> login de aplicación con permisos mínimos (sección 2).

Configura la cadena de conexión y las claves JWT (sección 4). Las credenciales demo son `admin` /
`Admin123!`.

```bash
dotnet run --project src/PruebaTecnica.Api
```

---

## 4. Connection string

La cadena de conexión se inyecta por configuración, nunca se commitea:

- **Local:** User Secrets (`ConnectionStrings:Default`).
- **Docker:** `docker-compose.yml` inyecta `ConnectionStrings__Default` contra el servicio `sqlserver`.
- **CI:** Testcontainers crea su propio SQL Server para las pruebas de integración.

```bash
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=PruebaTecnica;User Id=pruebatecnica_app;Password=TU_APP_PASSWORD;TrustServerCertificate=True;" --project src/PruebaTecnica.Api
dotnet user-secrets set "Security:JwtKey" "$(openssl rand -base64 48)" --project src/PruebaTecnica.Api
dotnet user-secrets set "Security:AuthUser" "admin" --project src/PruebaTecnica.Api
dotnet user-secrets set "Security:AuthPasswordHash" "iteraciones:saltBase64:hashBase64" --project src/PruebaTecnica.Api
```

---

## 5. Endpoints

Las rutas de negocio viven bajo `/api`; `/health` queda fuera del contrato. Las lecturas son
públicas y las escrituras requieren el JWT emitido por `POST /api/auth/token`.

| Método | Ruta | Auth | Resultado | Descripción |
|---|---|---|---|---|
| POST | `/api/auth/token` | Público | `200` / `401` | Emite un JWT válido por 60 minutos (extra) |
| GET | `/api/productos` | Público | `200` | Lista productos activos |
| GET | `/api/productos?incluirInactivos=true` | JWT | `200` / `401` | Lista también los inactivos (extra) |
| GET | `/api/productos/{id}` | Público | `200` / `404` | Obtiene un producto activo |
| POST | `/api/productos` | JWT | `201` + `Location` / `400` / `401` | Crea un producto |
| PUT | `/api/productos/{id}` | JWT | `200` / `400` / `401` / `404` | Actualiza un producto activo |
| DELETE | `/api/productos/{id}` | JWT | `204` / `401` / `404` | Eliminación lógica (`Activo = 0`) |
| GET | `/health` | Público | `200` | Estado del servicio |

---

## 6. Autenticación (extra)

El enunciado no exige autenticación; se añadió como buena práctica **sin bloquear las lecturas**.

- `POST /api/auth/token` valida un hash PBKDF2-SHA256 y emite un JWT HS256 de 60 minutos.
- Las escrituras exigen `Authorization: Bearer <token>`; las lecturas públicas siguen respondiendo sin token.
- El endpoint de token tiene rate limit de 10 solicitudes por minuto y por IP.
- Credenciales demo: `admin` / `Admin123!`.

---

## 7. Cómo probar

### 7.1 Swagger

1. Levanta la API (sección 3).
2. Abre `http://localhost:8080/swagger`.
3. Ejecuta `POST /api/auth/token` con `admin` / `Admin123!` y copia `accessToken`.
4. Pulsa **Authorize**, pega el token y prueba `POST`, `PUT` y `DELETE`.

### 7.2 Postman

Importa [`postman/PruebaTecnica.postman_collection.json`](postman/PruebaTecnica.postman_collection.json)
y [`postman/PruebaTecnica-Local.postman_environment.json`](postman/PruebaTecnica-Local.postman_environment.json),
selecciona el environment **PruebaTecnica - Local**, levanta el stack y ejecuta las carpetas `00` a
`05` con **Run collection**. Espera 60 segundos y ejecuta por separado `06 · Rate limit`.

| Carpeta | Qué valida | Resultado esperado |
|---|---|---|
| `00 · Health` | Disponibilidad | `200` con `status: ok` |
| `01 · Autenticación` | Token y acceso | `200`, `401`, `401` |
| `02 · Lecturas` | Listado y consulta | `200` solo activos, `404` |
| `03 · Escrituras (JWT)` | CRUD | `201` + `Location`, `200`, `204` |
| `04 · Verificación soft delete` | Efecto del DELETE | `404` y ausencia en el listado |
| `05 · Validaciones` | Reglas del enunciado | `400` con `mensaje` y `errores[]` |
| `06 · Rate limit` | 10 solicitudes/minuto | 10×`401` y la 11.ª `429` |

**Evidencias de la validación manual**

| Autenticación | Creación | Validación |
|:--:|:--:|:--:|
| <a href="docs/evidence/01-postman-token.png"><img src="docs/evidence/01-postman-token.png" width="260" alt="Token JWT"></a><br>**Token JWT** · `200 OK`, `tokenType: Bearer`, `expiresIn: 3600`. | <a href="docs/evidence/03-postman-crear.png"><img src="docs/evidence/03-postman-crear.png" width="260" alt="Creación 201"></a><br>**Creación** · `201 Created` con `Location` e id generado. | <a href="docs/evidence/06-postman-validacion-400.png"><img src="docs/evidence/06-postman-validacion-400.png" width="260" alt="Validación 400"></a><br>**Validación** · `400` con `mensaje` y `errores[]`. |
| <a href="docs/evidence/07-postman-401.png"><img src="docs/evidence/07-postman-401.png" width="260" alt="401 sin token"></a><br>**Sin token** · `401` con `WWW-Authenticate: Bearer`. | <a href="docs/evidence/05-postman-eliminar.png"><img src="docs/evidence/05-postman-eliminar.png" width="260" alt="DELETE 204"></a><br>**Soft delete** · `204 No Content`; el `GET` posterior devuelve `404`. | <a href="docs/evidence/08-postman-429.png"><img src="docs/evidence/08-postman-429.png" width="260" alt="Rate limit 429"></a><br>**Rate limit** · `429` en el intento `11/11`. |

Galería completa (13 capturas): [`docs/evidence/README.md`](docs/evidence/README.md). La guía de
importación y solución de problemas está en [`postman/README.md`](postman/README.md).

### 7.3 curl

```bash
# 1. Obtener token
TOKEN=$(curl -s -X POST http://localhost:8080/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"usuario":"admin","password":"Admin123!"}' \
  | python3 -c 'import sys,json; print(json.load(sys.stdin)["accessToken"])')

# 2. Crear producto
curl -X POST http://localhost:8080/api/productos \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"nombre":"Monitor Samsung","descripcion":"Monitor 27 pulgadas","precio":950000,"stock":8}'

# 3. Listar productos activos
curl http://localhost:8080/api/productos
```

Los errores de validación conservan el contrato del enunciado (`mensaje` y `errores[]`). La
respuesta completa es un `ProblemDetails` que añade `title`, `status`, `detail` e `instance`:

```json
{
  "title": "Solicitud inválida",
  "status": 400,
  "detail": "Existen errores de validación",
  "mensaje": "Existen errores de validación",
  "errores": [
    "El nombre es obligatorio",
    "El precio debe ser mayor que 0",
    "El stock no puede ser negativo"
  ]
}
```

---

## 8. Decisiones técnicas

| Decisión | Justificación |
|---|---|
| .NET 10 LTS | .NET 8 LTS finalizó soporte el 2026-11-10 y .NET 9 STS el 2026-05-12. .NET 10 LTS está soportado hasta noviembre de 2028. |
| Minimal APIs + Clean Architecture | El alcance es un CRUD de una entidad; la lógica vive en Application y el dominio no conoce EF Core ni HTTP. |
| EF Core 10 | Consultas parametrizadas con LINQ, sin concatenación de SQL, y repositorio sustituible en pruebas. |
| SQL Server 2022 + Testcontainers | Las pruebas de integración validan el mismo motor y el `database.sql` entregable, no un proveedor en memoria. |
| Eliminación lógica | Requisito de negocio: `Activo = 0` preserva el historial y evita borrados accidentales. |
| JWT en escrituras (extra) | El enunciado no lo exige; se añadió como buena práctica de seguridad sin bloquear las lecturas. |
| `database.sql` como fuente canónica | Requisito del enunciado; se evita duplicar el esquema con migraciones de EF Core. |
| UTC en `FechaCreacion` | Evita ambigüedad horaria; es una desviación consciente y documentada del `GETDATE()` del enunciado. |

---

## 9. Documentación adicional

- [Arquitectura y diagramas](docs/architecture.md)
- [Requisitos funcionales y de seguridad](docs/requirements/README.md)
- [OWASP Top 10 y controles aplicados](docs/requirements/security.md)
- [CI/CD, artefactos y releases](docs/ci-cd.md)
- [Evidencias de ejecución](docs/evidence/README.md)
- [Checklist de entrega](docs/delivery-checklist.md)
- [Guía de Postman](postman/README.md)

El repositorio incluye 125 pruebas automatizadas, SonarCloud, CodeQL, Gitleaks, imágenes en GHCR y
un release por tag. El detalle de cada pipeline está en [`docs/ci-cd.md`](docs/ci-cd.md).

---

## 10. Estructura y pruebas

```text
.
├── .github/                 # CI, CodeQL, Gitleaks, plantillas y Dependabot
├── docker/                  # Script de inicialización de la base
├── docs/
│   ├── evidence/            # Capturas de validación manual
│   └── requirements/        # Requisitos funcionales, seguridad y decisiones
├── postman/                 # Colección y environment para la validación manual
├── src/
│   ├── PruebaTecnica.Domain/
│   ├── PruebaTecnica.Application/
│   ├── PruebaTecnica.Infrastructure/
│   └── PruebaTecnica.Api/
├── tests/
│   ├── PruebaTecnica.UnitTests/
│   └── PruebaTecnica.IntegrationTests/   # Contract/ + Integration/ (Testcontainers)
├── database.sql
├── Dockerfile
├── Dockerfile.dbinit
├── docker-compose.yml
├── docker-compose.release.yml
└── PruebaTecnica.sln
```

```bash
# Unitarias
dotnet test tests/PruebaTecnica.UnitTests

# Contrato HTTP (repositorio fake) e integración real con SQL Server 2022
dotnet test tests/PruebaTecnica.IntegrationTests
```

`IntegrationTests` contiene dos grupos:

- **Contrato** (`Contract/`): valida el pipeline HTTP con un repositorio fake; rápido y sin Docker.
- **Integración** (`Integration/`): arranca un contenedor SQL Server 2022 con Testcontainers, ejecuta
  el `database.sql` real (incluido el splitter de `GO`) y prueba 200/201/204/400/401/404, la
  eliminación lógica y la idempotencia del script.

Estado actual: **72 unitarias + 36 de contrato + 17 de integración = 125 pruebas**. La suite de
integración requiere Docker; el primer arranque descarga la imagen de SQL Server (~1.7 GB).
