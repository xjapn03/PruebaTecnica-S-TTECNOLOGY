# Prueba Técnica — CRUD de Productos (.NET 10 + SQL Server)

API REST para la gestión de productos con eliminación lógica, validaciones de negocio,
autenticación JWT en las escrituras y un pipeline de calidad y seguridad automatizado.

Este repositorio implementa el enunciado de la prueba técnica y, además, demuestra el enfoque
DevSecOps que exige la vacante: Clean Architecture pragmática, SAST en CI/CD, gestión segura de
secretos y remediación de OWASP Top 10.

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
| Calidad y seguridad | SonarCloud, `dotnet list package --vulnerable` |
| Base de datos | SQL Server 2022; Docker Compose |
| CI/CD | GitHub Actions |

---

## Arquitectura

Clean Architecture pragmática con la regla de dependencias apuntando al dominio.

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
        int Id PK
        varchar Nombre "varchar(100), obligatorio"
        varchar Descripcion "varchar(500), opcional"
        decimal Precio "decimal(18,2), mayor que 0"
        int Stock "no negativo"
        bit Activo "bandera de eliminación lógica"
        datetime FechaCreacion "default GETUTCDATE()"
    }
```

La tabla `Productos` es la única entidad del alcance. La eliminación es lógica: nunca se ejecuta
`DELETE FROM`; se actualiza `Activo = 0`.

El servicio `db-init` crea el login `pruebatecnica_app` con `SELECT`, `INSERT` y `UPDATE` sobre
`dbo.Productos` y `DENY DELETE`; `sa` solo se usa para inicializar. La cadena de la API usa ese
login. `TrustServerCertificate=True` es una comodidad local: en producción usa un certificado
confiable y `Encrypt=True;TrustServerCertificate=False`.

> El enunciado usa `GETDATE()`. La implementación usa UTC (`GETUTCDATE()` y `DateTime.UtcNow`) para
> evitar ambigüedad horaria; la desviación está registrada en `docs/requirements/README.md`.

---

## Autenticación

Las lecturas son públicas. Las escrituras requieren un JWT emitido por `POST /api/auth/token`.
El endpoint de token tiene rate limit de ventana fija (10 solicitudes por minuto y por IP).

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
- Credenciales comparadas contra un hash PBKDF2 con `CryptographicOperations.FixedTimeEquals`.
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
| SonarCloud + CodeQL como SAST | SonarCloud aporta calidad y cobertura; CodeQL añade análisis de flujo de datos específico de C#. |
| Testcontainers con SQL Server 2022 | Las pruebas de integración validan el mismo motor y el `database.sql` entregable, no un proveedor en memoria. |
| `database.sql` como fuente canónica | Requisito del enunciado. Se evita duplicar el esquema con migraciones de EF Core. |
| Eliminación lógica | Requisito de negocio. `Activo = 0` preserva el historial y evita borrados accidentales. |

---

## Seguridad: estado actual (OWASP Top 10)

### Implementado

| Riesgo | Mitigación actual |
|---|---|
| A01 Broken Access Control | JWT obligatorio en POST/PUT/DELETE; lecturas públicas; Swagger `Authorize` configurado. |
| A02 Cryptographic Failures | HMAC-SHA256, clave de 32+ bytes fuera del repositorio y PBKDF2 para credenciales. |
| A03 Injection | EF Core con LINQ y consultas parametrizadas; sin concatenación de SQL. |
| A04 Insecure Design | Invariantes en el dominio y validación de formato en DTOs. |
| A05 Security Misconfiguration | ProblemDetails, 500 genérico sin stack traces, cabeceras de seguridad, `AllowedHosts` por entorno, HTTPS/HSTS configurable, Swagger con flag y login de aplicación con permisos mínimos. |
| A07 Identification and Authentication Failures | Token de 60 minutos, validación de firma/algoritmo/claims, errores genéricos y rate limit en `/api/auth/token`. |
| A08 Software and Data Integrity Failures | Verificación de dependencias vulnerables, Gitleaks sobre el historial, CodeQL para C# y actions fijadas por SHA. |
| A09 Security Logging and Monitoring Failures | Errores inesperados registrados en servidor sin secretos; el cliente solo recibe un mensaje genérico. |
| A10 SSRF | No aplica: la API no consume URLs externas. |

---

## Requisitos

- .NET 10 SDK.
- Docker con Compose v2 para SQL Server, las pruebas de integración y la ejecución con un solo comando.
- SQL Server 2022 si se ejecuta sin contenedores.

---

## Base de datos

El archivo `database.sql` crea la base `PruebaTecnica`, la tabla `Productos` y los registros iniciales.
Es idempotente y es la fuente canónica del esquema.

```sql
CREATE TABLE Productos
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL,
    Descripcion VARCHAR(500) NULL,
    Precio DECIMAL(18,2) NOT NULL,
    Stock INT NOT NULL,
    Activo BIT NOT NULL DEFAULT 1,
    FechaCreacion DATETIME NOT NULL DEFAULT GETUTCDATE()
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

## Endpoints

| Método | Ruta | Auth | Descripción |
|---|---|---|---|
| POST | `/api/auth/token` | Público | Emite un JWT válido por 60 minutos |
| GET | `/api/productos` | Público | Lista productos activos |
| GET | `/api/productos/{id}` | Público | Obtiene un producto activo |
| POST | `/api/productos` | JWT | Crea un producto |
| PUT | `/api/productos/{id}` | JWT | Actualiza un producto activo |
| DELETE | `/api/productos/{id}` | JWT | Eliminación lógica |
| GET | `/health` | Público | Estado del servicio |

### Ejemplo de uso

```bash
# 1. Obtener token
TOKEN=$(curl -s -X POST http://localhost:8080/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"usuario":"admin","password":"TU_PASSWORD"}' | jq -r '.accessToken')

# 2. Crear producto
curl -X POST http://localhost:8080/api/productos \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"nombre":"Monitor Samsung","descripcion":"Monitor 27 pulgadas","precio":950000,"stock":8}'

# 3. Listar productos activos
curl http://localhost:8080/api/productos
```

Errores de validación:

```json
{
  "mensaje": "Existen errores de validación",
  "errores": [
    "El nombre es obligatorio",
    "El precio debe ser mayor que 0",
    "El stock no puede ser negativo"
  ]
}
```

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
(~1.7 GB). Estado actual: **64 unitarias + 34 de contrato + 14 de integración = 112 pruebas**.

---

## CI/CD

El workflow `.github/workflows/ci.yml` se ejecuta en `main` y `develop`, y en cada Pull Request:

1. Restaura y compila la solución con .NET 10.
2. Ejecuta las pruebas unitarias, de contrato y de integración (Testcontainers con SQL Server 2022)
   con cobertura en formato OpenCover.
3. Publica el análisis en SonarCloud (`SONAR_TOKEN` como secreto de GitHub).
4. Falla si `dotnet list package --vulnerable --include-transitive` encuentra dependencias vulnerables.
5. Ejecuta Gitleaks sobre el historial (`.github/workflows/secrets.yml`) y CodeQL sobre C#
   (`.github/workflows/codeql.yml`).

Un job adicional, `docker-build`, construye las imágenes de la API y de `db-init` y valida la
sintaxis de `docker-compose.yml`. Todas las actions de los workflows están fijadas por SHA y
Dependabot las mantiene actualizadas.

---

## Estructura del repositorio

```text
.
├── .github/                 # CI, plantillas de issues y PR, labels, dependabot
├── docker/                  # Script de inicialización de la base
├── docs/requirements/       # Requisitos funcionales, seguridad y decisiones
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
└── PruebaTecnica.sln
```

---

## Estrategia de ramas

GitFlow ligero: `feature/*` hacia `develop`, y `develop` hacia `main` mediante Pull Request aprobado.

```mermaid
gitGraph
    commit id: "initial"
    branch develop
    checkout develop
    commit id: "phase-0"
    branch "feature/productos-crud"
    checkout "feature/productos-crud"
    commit id: "feat(domain)"
    commit id: "feat(api)"
    checkout develop
    merge "feature/productos-crud" id: "PR approved"
    checkout main
    merge develop id: "release"
```

Reglas:

- `main` y `develop` están protegidas: no se permite push directo.
- Los commits siguen Conventional Commits en inglés.
- Los Pull Requests incluyen checklist de seguridad y requieren validación humana.
- El autor nunca fusiona su propio Pull Request.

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

La lista de verificación final está en
[`docs/delivery-checklist.md`](docs/delivery-checklist.md).
