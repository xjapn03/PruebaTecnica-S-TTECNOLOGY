# Prueba Técnica — CRUD de Productos (.NET 10 + SQL Server)

[![CI](https://github.com/xjapn03/PruebaTecnica-S-TTECNOLOGY/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/xjapn03/PruebaTecnica-S-TTECNOLOGY/actions/workflows/ci.yml)

API REST para la gestión de productos con eliminación lógica, validaciones de negocio,
autenticación JWT en las escrituras y un pipeline de calidad y seguridad automatizado.

Este repositorio implementa el enunciado de la prueba técnica y, además, demuestra el enfoque
DevSecOps que exige la vacante: Clean Architecture pragmática, SAST en CI/CD, gestión segura de
secretos y remediación de OWASP Top 10.

Incluye una colección Postman con su environment para que el evaluador valide todo el flujo sin
escribir comandos: token, CRUD, validaciones, `401` y rate limit.

Requisitos versionados: [`docs/requirements/`](docs/requirements/README.md).

---

## Stack

| Componente | Tecnología |
|---|---|
| Runtime | .NET 10 LTS |
| Framework web | ASP.NET Core Minimal APIs |
| Documentación | OpenAPI nativo de .NET 10 + Swagger UI en `/swagger` |
| Persistencia | Entity Framework Core 10 + SQL Server 2022 |
| Validación | FluentValidation |
| Autenticación | JWT Bearer (HMAC-SHA256), PBKDF2 y rate limit |
| Pruebas | xUnit; Testcontainers con SQL Server 2022 real |
| Prueba manual | Postman: colección y environment en [`postman/`](postman/README.md) |
| Entrega continua | GHCR, artefactos de pruebas/Newman y GitHub Releases |
| Calidad y seguridad | SonarCloud, `dotnet list package --vulnerable` |
| Base de datos | SQL Server 2022; Docker Compose |
| CI/CD | GitHub Actions |

---

## Arquitectura

Clean Architecture pragmática con la regla de dependencias apuntando al dominio: el dominio no
conoce EF Core ni HTTP, Application orquesta los casos de uso, Infrastructure encapsula SQL Server,
JWT y hashing, y Api compone el pipeline y los endpoints. Esa separación permite probar las reglas
sin base de datos y sustituir adaptadores sin tocar el negocio.

```mermaid
flowchart TD
    Client["Cliente HTTP / Swagger UI"]

    subgraph ApiLayer["PruebaTecnica.Api"]
        MW["Middleware Pipeline<br/>ExceptionHandler · SecurityHeaders · RateLimiter · AuthN/AuthZ"]
        EP["Minimal API Endpoints"]
    end

    subgraph AppLayer["PruebaTecnica.Application"]
        SVC["ProductoService / AuthService"]
        VAL["FluentValidation"]
    end

    subgraph DomLayer["PruebaTecnica.Domain"]
        ENT["Producto<br/>Invariantes de negocio"]
    end

    subgraph InfraLayer["PruebaTecnica.Infrastructure"]
        REPO["ProductoRepository"]
        SEC["JwtTokenService / Pbkdf2PasswordHasher"]
        DB[("SQL Server 2022")]
    end

    Client --> MW --> EP
    EP --> SVC
    SVC --> VAL
    SVC --> ENT
    SVC --> REPO
    REPO --> DB
    EP --> SEC

    classDef client fill:#30363d,stroke:#8b949e,color:#ffffff
    classDef api fill:#1f6feb,stroke:#0b3d91,color:#ffffff
    classDef app fill:#238636,stroke:#0f5323,color:#ffffff
    classDef domain fill:#8957e5,stroke:#4c2889,color:#ffffff
    classDef infra fill:#9e6a03,stroke:#5c3d02,color:#ffffff

    class Client client
    class MW,EP api
    class SVC,VAL app
    class ENT domain
    class REPO,SEC,DB infra
```

| Capa | Responsabilidad | Depende de |
|---|---|---|
| Domain | Entidad `Producto`, invariantes, excepciones de dominio | Solo BCL |
| Application | Casos de uso, DTOs, validadores, interfaces | Domain |
| Infrastructure | `DbContext`, repositorio, JWT y hashing | Domain + Application |
| Api | Endpoints, middleware, DI, configuración | Todas las anteriores |

### Flujo de una petición

```mermaid
sequenceDiagram
    autonumber
    participant C as Cliente
    participant M as Middlewares
    participant E as Endpoint
    participant S as Servicio
    participant R as Repositorio
    participant D as SQL Server

    C->>M: Solicitud HTTP
    M->>E: Continúa tras excepciones, cabeceras y auth
    E->>S: DTO validado
    S->>R: Operación de dominio
    R->>D: EF Core (consulta parametrizada)
    D-->>R: Filas
    R-->>S: Entidad
    S-->>E: DTO de respuesta
    E-->>C: JSON + código HTTP
```

---

## Modelo de datos

```mermaid
erDiagram
    PRODUCTOS {
        int Id PK "IDENTITY(1,1), PK_Productos"
        varchar Nombre "varchar(100), obligatorio"
        varchar Descripcion "varchar(500), opcional"
        decimal Precio "decimal(18,2), mayor que 0"
        int Stock "no negativo"
        bit Activo "bandera de eliminación lógica"
        datetime FechaCreacion "default GETUTCDATE()"
    }
```

| Campo | Tipo | Restricción |
|---|---|---|
| `Id` | `INT` | `PRIMARY KEY`, `IDENTITY(1,1)` |
| `Nombre` | `VARCHAR(100)` | `NOT NULL` |
| `Descripcion` | `VARCHAR(500)` | `NULL` |
| `Precio` | `DECIMAL(18,2)` | `NOT NULL`, mayor que 0 |
| `Stock` | `INT` | `NOT NULL`, no negativo |
| `Activo` | `BIT` | `NOT NULL`, default `1` |
| `FechaCreacion` | `DATETIME` | `NOT NULL`, default `GETUTCDATE()` |

La tabla `Productos` es la única entidad del alcance. La eliminación es lógica: nunca se ejecuta
`DELETE FROM`; se actualiza `Activo = 0`.

El servicio `db-init` crea el login `pruebatecnica_app` con `SELECT`, `INSERT` y `UPDATE` sobre
`dbo.Productos` y `DENY DELETE`; `sa` solo se usa para inicializar. La cadena de la API usa ese
login. `TrustServerCertificate=True` es una comodidad local: en producción usa un certificado
confiable y `Encrypt=True;TrustServerCertificate=False`.

> El enunciado usa `GETDATE()`. La implementación usa UTC (`GETUTCDATE()` y `DateTime.UtcNow`) para
> evitar ambigüedad horaria; la desviación está registrada en `docs/requirements/README.md`.

---

## Endpoints

Todas las rutas de negocio viven bajo `/api`. Las lecturas son públicas y las escrituras requieren
el JWT emitido por `POST /api/auth/token`; `/health` queda fuera del contrato de negocio. La única
lectura protegida es el listado con `?incluirInactivos=true`.

| Método | Ruta | Auth | Resultado | Descripción |
|---|---|---|---|---|
| POST | `/api/auth/token` | Público | `200` / `401` | Emite un JWT válido por 60 minutos |
| GET | `/api/productos` | Público | `200` | Lista productos activos |
| GET | `/api/productos?incluirInactivos=true` | JWT | `200` / `401` | Lista también los inactivos |
| GET | `/api/productos/{id}` | Público | `200` / `404` | Obtiene un producto activo |
| POST | `/api/productos` | JWT | `201` + `Location` / `400` / `401` | Crea un producto |
| PUT | `/api/productos/{id}` | JWT | `200` / `400` / `401` / `404` | Actualiza un producto activo |
| DELETE | `/api/productos/{id}` | JWT | `204` / `401` / `404` | Eliminación lógica (`Activo = 0`) |
| GET | `/health` | Público | `200` | Estado del servicio |

---

## Estructura del repositorio

El código de producción (`src/`), las pruebas (`tests/`) y los artefactos de entrega (`docs/` y
`postman/`) están separados para que la regla de dependencias sea verificable y para que el
evaluador encuentre rápido cada pieza:

- `src/`: cuatro proyectos, una capa por proyecto (Domain, Application, Infrastructure y Api).
- `tests/`: unitarias y de integración; las de contrato usan un repositorio fake y las de integración
  levantan SQL Server 2022 real con Testcontainers.
- `docs/` y `postman/`: requisitos, checklist, evidencias y la validación manual reproducible.

```text
.
├── .github/                 # CI, plantillas de issues y PR, labels, dependabot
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
├── gitleaks.toml
├── Dockerfile
├── Dockerfile.dbinit
├── docker-compose.yml
├── docker-compose.release.yml
└── PruebaTecnica.sln
```

---

## Autenticación

Las lecturas son públicas, salvo `GET /api/productos?incluirInactivos=true`, que requiere JWT para
no exponer productos eliminados lógicamente. Las escrituras requieren un JWT emitido por
`POST /api/auth/token`. El endpoint de token tiene rate limit de ventana fija (10 solicitudes por
minuto y por IP).

```mermaid
sequenceDiagram
    autonumber
    participant C as Cliente
    participant A as API
    participant T as JwtTokenService

    C->>A: POST /api/auth/token { usuario, password }
    A->>A: Verifica hash PBKDF2 en tiempo constante
    A->>T: Genera token HS256
    T-->>A: JWT con expiración de 60 minutos
    A-->>C: 200 { accessToken, tokenType, expiresIn }

    C->>A: POST /api/productos + Authorization: Bearer
    A->>A: Valida firma, algoritmo, iss, aud, exp y nbf
    A-->>C: 201 Created + Location
```

Controles aplicados:

- Algoritmo fijado explícitamente (`ValidAlgorithms = [HmacSha256]`) para bloquear `alg:none` y la confusión de algoritmos.
- Validación de `exp`, `nbf`, `iss`, `aud` y firma; `ClockSkew` reducido.
- Clave de firma (`Security__JwtKey`, mínimo 32 bytes) fuera del repositorio.
- Credenciales comparadas contra un hash PBKDF2-SHA256 con al menos 600.000 iteraciones y
  `CryptographicOperations.FixedTimeEquals`; el arranque rechaza hashes por debajo del mínimo.
- Rate limit de ventana fija sobre `/api/auth/token`.

---

## Eliminación lógica

```mermaid
flowchart LR
    A["DELETE /api/productos/{id}"] --> B{"¿Existe y está activo?"}
    B -- No --> C["404 Not Found"]
    B -- Sí --> D["UPDATE Productos SET Activo = 0"]
    D --> E["204 No Content"]
    E --> F["GET ya no lo devuelve"]
```

---

## Decisiones técnicas

| Decisión | Justificación |
|---|---|
| .NET 10 LTS | .NET 8 LTS finalizó soporte el 2026-11-10 y .NET 9 STS el 2026-05-12. .NET 10 LTS está soportado hasta noviembre de 2028; usar una versión sin parches de seguridad contradice el enfoque DevSecOps. |
| Paquetes Microsoft fijados a 10.0.x | NuGet ya publica versiones 11.x para .NET 11; fijar 10.0.x evita que `dotnet add package` resuelva una versión incompatible con `net10.0`. |
| Minimal APIs | El alcance es un CRUD de una entidad. La lógica reside en Application, por lo que una migración futura a Controllers no exige reescribir el dominio. |
| OpenAPI nativo + Swagger UI | .NET 10 genera el documento OpenAPI con `Microsoft.AspNetCore.OpenApi` (el enfoque actual del framework) y Swagger UI lo expone en `/swagger`, cumpliendo el requisito del enunciado sin un generador de documento de terceros. |
| Sin CQRS ni MediatR | Añaden ceremonia sin valor para una sola entidad. |
| JWT en lugar de API key | Tokens stateless con expiración corta, validación de claims y algoritmo fijado; alineado con el control de acceso de la vacante. |
| PBKDF2-SHA256 con 600.000 iteraciones | Sigue la recomendación vigente de OWASP para contraseñas y el arranque rechaza hashes más débiles. |
| `ForwardedHeaders` con allowlist | Detrás de un proxy, el rate limit necesita la IP real; solo se aceptan `X-Forwarded-*` de proxies configurados. |
| SonarCloud + CodeQL como SAST | SonarCloud aporta calidad y cobertura; CodeQL añade análisis de flujo de datos específico de C#. |
| Testcontainers con SQL Server 2022 | Las pruebas de integración validan el mismo motor y el `database.sql` entregable, no un proveedor en memoria. |
| `database.sql` como fuente canónica | Requisito del enunciado. Se evita duplicar el esquema con migraciones de EF Core. |
| Eliminación lógica | Requisito de negocio. `Activo = 0` preserva el historial y evita borrados accidentales. |

---

## Seguridad: estado actual (OWASP Top 10)

### Implementado

| Riesgo | Mitigación actual |
|---|---|
| A01 Broken Access Control | JWT obligatorio en POST/PUT/DELETE y en `?incluirInactivos=true`; lecturas públicas; Swagger `Authorize` configurado. |
| A02 Cryptographic Failures | HMAC-SHA256, clave de 32+ bytes fuera del repositorio y PBKDF2-SHA256 con 600.000 iteraciones como mínimo. |
| A03 Injection | EF Core con LINQ y consultas parametrizadas; sin concatenación de SQL. |
| A04 Insecure Design | Invariantes en el dominio y validación de formato en DTOs. |
| A05 Security Misconfiguration | ProblemDetails, 500 genérico sin stack traces, cabeceras de seguridad, `AllowedHosts` por entorno, HTTPS/HSTS configurable, `ForwardedHeaders` solo desde proxies conocidos, Swagger con flag, SQL Server en loopback y login de aplicación con permisos mínimos. |
| A07 Identification and Authentication Failures | Token de 60 minutos, validación de firma/algoritmo/claims, errores genéricos y rate limit en `/api/auth/token`. |
| A08 Software and Data Integrity Failures | Verificación de dependencias vulnerables, Gitleaks sobre el historial, CodeQL para C# y actions fijadas por SHA. |
| A09 Security Logging and Monitoring Failures | Errores inesperados registrados en servidor sin secretos; el cliente solo recibe un mensaje genérico. |
| A10 SSRF | No aplica: la API no consume URLs externas. |

---

## Requisitos

- .NET 10 SDK.
- Docker con Compose v2 para SQL Server, las pruebas de integración y la ejecución con un solo comando.
- SQL Server 2022 si se ejecuta sin contenedores.
- Postman (recomendado para la validación manual): importa los dos archivos de [`postman/`](postman/README.md).

---

## Base de datos

El archivo `database.sql` crea la base `PruebaTecnica`, la tabla `Productos` y los registros iniciales.
Es idempotente y es la fuente canónica del esquema.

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

---

## Ejecución

### Opción A — Docker Compose

```bash
cp .env.example .env
# Editar .env: contraseña de SQL Server y clave JWT (openssl rand -base64 48)
docker compose up -d --build
```

Servicios:

- `sqlserver`: SQL Server 2022 con volumen persistente y healthcheck.
- `db-init`: espera al healthcheck, ejecuta `database.sql` y termina.
- `api`: arranca cuando `db-init` finaliza correctamente, con usuario no root.

SQL Server se publica solo en `127.0.0.1:1433` para que `sqlcmd` y las pruebas locales funcionen sin
exponer el puerto a la red. Si usas un proxy inverso delante de la API, declara su IP en
`Security__KnownProxies__0` para que `X-Forwarded-For` y `X-Forwarded-Proto` sean confiables.

- API: `http://localhost:8080`
- Swagger: `http://localhost:8080/swagger`
- Health check: `http://localhost:8080/health`

Para detener el entorno: `docker compose down`. Para borrar también los datos:
`docker compose down -v`.

### Opción B — Local

> Requiere un SQL Server 2022 accesible y `sqlcmd` (mssql-tools18). Aplica el esquema y crea el
> login de aplicación con permisos mínimos.

```bash
sqlcmd -S localhost,1433 -U sa -P 'TU_SA_PASSWORD' -C -b -i database.sql
sqlcmd -S localhost,1433 -U sa -P 'TU_SA_PASSWORD' -C -b -v APP_PASSWORD='TU_APP_PASSWORD' -i docker/create-app-login.sql
```

> Configura la cadena de conexión y las claves JWT. Las credenciales demo son `admin` /
> `Admin123!`; el hash PBKDF2 de ejemplo está en `.env.example`.

```bash
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=PruebaTecnica;User Id=pruebatecnica_app;Password=TU_APP_PASSWORD;TrustServerCertificate=True;" --project src/PruebaTecnica.Api
dotnet user-secrets set "Security:JwtKey" "$(openssl rand -base64 48)" --project src/PruebaTecnica.Api
dotnet user-secrets set "Security:AuthUser" "admin" --project src/PruebaTecnica.Api
dotnet user-secrets set "Security:AuthPasswordHash" "iteraciones:saltBase64:hashBase64" --project src/PruebaTecnica.Api
dotnet run --project src/PruebaTecnica.Api
```

### Connection string

La cadena de conexión se inyecta por configuración, nunca se commitea:

- Local: User Secrets (`ConnectionStrings:Default`).
- Docker: `docker-compose.yml` inyecta `ConnectionStrings__Default` contra el servicio `sqlserver`.
- CI: Testcontainers crea su propio SQL Server para las pruebas de integración.

---

## Probar con Postman

La vía recomendada para la validación manual es la colección incluida; no requiere editar requests
ni escribir comandos.

1. Importa `postman/PruebaTecnica.postman_collection.json` y
   `postman/PruebaTecnica-Local.postman_environment.json`.
2. Selecciona el environment **PruebaTecnica - Local**.
3. Levanta la aplicación con `docker compose up -d --build`.
4. Ejecuta las carpetas `00` a `05` con **Run collection**.
5. Espera 60 segundos y ejecuta por separado `06 · Rate limit`.

| Carpeta | Qué valida | Resultado esperado |
|---|---|---|
| `00 · Health` | Disponibilidad | `200` con `status: ok` |
| `01 · Autenticación` | Token y acceso | `200`, `401`, `401` |
| `02 · Lecturas` | Listado y consulta | `200` solo activos, `404` |
| `03 · Escrituras (JWT)` | CRUD | `201` + `Location`, `200`, `204` |
| `04 · Verificación soft delete` | Efecto del DELETE | `404` y ausencia en el listado |
| `05 · Validaciones` | Reglas del enunciado | `400` con `mensaje` y `errores[]` |
| `06 · Rate limit` | 10 solicitudes/minuto | 10×`401` y la 11.ª `429` |

La guía completa de importación, orden, rate limit y solución de problemas está en
[`postman/README.md`](postman/README.md).

---

## Ejemplo de uso con curl

```bash
# 1. Obtener token
TOKEN=$(curl -s -X POST http://localhost:8080/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"usuario":"admin","password":"TU_PASSWORD"}' \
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

## Evidencia de ejecución

Todas las capturas corresponden a una ejecución real sobre `docker compose` con SQL Server 2022.

**Autenticación y CRUD**

| Token JWT | Listado de productos activos |
|:--:|:--:|
| <a href="docs/evidence/01-postman-token.png"><img src="docs/evidence/01-postman-token.png" width="400" alt="Token JWT emitido"></a><br>**Token JWT** · `200 OK`, `tokenType: Bearer`, `expiresIn: 3600`. El token aparece redactado. | <a href="docs/evidence/02-postman-listar.png"><img src="docs/evidence/02-postman-listar.png" width="400" alt="Listado de productos activos"></a><br>**Listado** · devuelve las tres semillas con `activo: true`. |
| <a href="docs/evidence/03-postman-crear.png"><img src="docs/evidence/03-postman-crear.png" width="400" alt="Creación de producto"></a><br>**Creación** · `201 Created`, cabecera `Location` e id generado. | <a href="docs/evidence/04-postman-actualizar.png"><img src="docs/evidence/04-postman-actualizar.png" width="400" alt="Actualización de producto"></a><br>**Actualización** · `200 OK` con nombre, precio y stock actualizados. |

**Eliminación lógica**

| DELETE en la API | Fila preservada en SQL Server |
|:--:|:--:|
| <a href="docs/evidence/05-postman-eliminar.png"><img src="docs/evidence/05-postman-eliminar.png" width="400" alt="Eliminación lógica"></a><br>**DELETE** · `204 No Content`; el `GET` posterior devuelve `404`. | <a href="docs/evidence/11-db-soft-delete.png"><img src="docs/evidence/11-db-soft-delete.png" width="400" alt="Fila preservada con Activo cero"></a><br>**SQL Server** · la fila permanece con `Activo = 0`. |

**Validación y seguridad**

| Validación `400` | Escritura sin token `401` |
|:--:|:--:|
| <a href="docs/evidence/06-postman-validacion-400.png"><img src="docs/evidence/06-postman-validacion-400.png" width="400" alt="Error de validación 400"></a><br>**Validación** · `400` con `mensaje` y `errores[]` del enunciado. | <a href="docs/evidence/07-postman-401.png"><img src="docs/evidence/07-postman-401.png" width="400" alt="Escritura sin token"></a><br>**Autorización** · `401` con `WWW-Authenticate: Bearer`. |

| Rate limit |
|:--:|
| <a href="docs/evidence/08-postman-429.png"><img src="docs/evidence/08-postman-429.png" width="800" alt="Rate limit 429"></a><br>**Rate limit** · diez intentos `401` y `429 Too Many Requests` en el intento `11/11`. |

**Operación y calidad**

| Swagger UI | Docker Compose |
|:--:|:--:|
| <a href="docs/evidence/09-swagger-authorize.png"><img src="docs/evidence/09-swagger-authorize.png" width="400" alt="Swagger UI con Authorize"></a><br>**Swagger** · esquema Bearer y botón `Authorize` en `/swagger`. | <a href="docs/evidence/10-docker-compose-ps.png"><img src="docs/evidence/10-docker-compose-ps.png" width="400" alt="Servicios de Docker Compose"></a><br>**Compose** · `sqlserver` healthy, `db-init` con exit 0 y `api` arriba. |
| <a href="docs/evidence/12-tests-113.png"><img src="docs/evidence/12-tests-113.png" width="400" alt="Suite completa de pruebas"></a><br>**Pruebas** · 113 pruebas aprobadas. | <a href="docs/evidence/13-ci-checks.png"><img src="docs/evidence/13-ci-checks.png" width="400" alt="Checks del PR en verde"></a><br>**CI** · Build/Test, Sonar, Docker, Gitleaks y CodeQL en verde. |

---

## Pruebas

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

La suite de integración requiere Docker. El primer arranque descarga la imagen de SQL Server
(~1.7 GB). Estado actual: **64 unitarias + 34 de contrato + 15 de integración = 113 pruebas**.

La colección Postman complementa la suite automatizada: reproduce el flujo del enunciado sobre la
API real y sirve como evidencia de validación manual.

---

## CI/CD

El workflow `.github/workflows/ci.yml` se ejecuta en cada Pull Request, en `main` y `develop`, y en
los tags `v*`.

| Job | Cuándo | Qué hace |
|---|---|---|
| `build-test-sonar` | Siempre | Compila, ejecuta las 113 pruebas, genera TRX y cobertura, publica SonarCloud y falla ante dependencias vulnerables. |
| `docker-build` | Siempre | Construye las imágenes de la API y de `db-init` y valida los dos Compose. |
| `newman-e2e` | Siempre | Levanta el stack con Compose, espera `/health` y ejecuta la colección Postman completa con Newman. |
| `publish-images` | Push a `main` o tag `v*` | Publica `pruebatecnica-api` y `pruebatecnica-dbinit` en GHCR con SBOM y provenance. |
| `release` | Tag `v*` | Crea el release de GitHub y adjunta evidencias, cobertura y digests. |

Gitleaks (`.github/workflows/secrets.yml`) y CodeQL (`.github/workflows/codeql.yml`) cubren el
análisis de secretos y de código. Todas las actions están fijadas por SHA y Dependabot las mantiene
actualizadas.

### Artefactos

Cada ejecución de `ci.yml` publica:

| Artefacto | Contenido |
|---|---|
| `test-results` | Resultados TRX de unitarias, contrato e integración. |
| `coverage` | Cobertura OpenCover usada por SonarCloud. |
| `coverage-report` | Reporte HTML completo y resumen de cobertura. |
| `newman-report` | Resultado de la colección Postman en JSON y HTML. |
| `image-digests` | Digests de las imágenes publicadas en GHCR. |

Se descargan desde la pestaña **Actions** del workflow o desde el release.

### Imágenes y release

En cada push a `main` y en cada tag `v*` se publican:

- `ghcr.io/xjapn03/pruebatecnica-api`
- `ghcr.io/xjapn03/pruebatecnica-dbinit`

Tags de imagen: `main`, `latest` y `sha-<commit>` en cada push a `main`; `1.0.0`, `1.0`, `latest` y `sha-<commit>` en tags de release.

Para crear un release:

```bash
git tag -a v1.0.0 -m "PruebaTecnica v1.0.0"
git push origin v1.0.0
```

El workflow crea el release con notas generadas y adjunta el paquete de evidencias
(`release-evidence-v1.0.0.tar.gz`), `docker-compose.release.yml`, el reporte Newman, el reporte HTML
de cobertura (`coverage-report-v1.0.0.zip`) y los digests de las imágenes.

Para levantar la versión publicada:

```bash
IMAGE_TAG=1.0.0 docker compose -f docker-compose.release.yml up -d
```

El Compose de release usa las imágenes de GHCR en lugar de compilar localmente. Release actual:
[`v1.0.0`](https://github.com/xjapn03/PruebaTecnica-S-TTECNOLOGY/releases/tag/v1.0.0).

---

## Estrategia de ramas

GitFlow ligero: `feature/*` hacia `develop` y `develop` hacia `main` mediante Pull Request.

- `main` y `develop` están protegidas: no se permite push directo.
- Los commits siguen Conventional Commits en inglés.

---

## Estado del proyecto

- [x] Fase 0 — Bootstrap, arquitectura base, CI inicial y documentación.
- [x] Fase 1 — Dominio y pruebas unitarias.
- [x] Fase 2 — Application, DTOs y validación.
- [x] Fase 3 — Infrastructure y `database.sql`.
- [x] Fase 4 — API core, ProblemDetails y Swagger.
- [x] Fase 5 — Autenticación JWT y rate limit.
- [x] Fase 6 — Pruebas de integración con Testcontainers y SQL Server 2022.
- [x] Fase 7 — Docker y Docker Compose.
- [x] Fase 8 — SonarCloud y gate de dependencias (entregado con la Fase 0, PR #11).
- [x] Fase 9 — Documentación final y artefactos de GitHub.
- [x] Entrega continua — TRX, cobertura HTML, Newman, imágenes GHCR y release por tag.

La lista de verificación final está en
[`docs/delivery-checklist.md`](docs/delivery-checklist.md).
