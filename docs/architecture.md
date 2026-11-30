# Arquitectura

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

## Flujo de una petición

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
> evitar ambigüedad horaria; la desviación está registrada en [`requirements/README.md`](requirements/README.md).

## Eliminación lógica

```mermaid
flowchart LR
    A["DELETE /api/productos/{id}"] --> B{"¿Existe y está activo?"}
    B -- No --> C["404 Not Found"]
    B -- Sí --> D["UPDATE Productos SET Activo = 0"]
    D --> E["204 No Content"]
    E --> F["GET ya no lo devuelve"]
```

## Estructura de capas

- `src/PruebaTecnica.Domain`: entidad `Producto`, invariantes y excepciones de dominio.
- `src/PruebaTecnica.Application`: casos de uso, DTOs, validadores e interfaces.
- `src/PruebaTecnica.Infrastructure`: `DbContext`, repositorio, JWT y hashing.
- `src/PruebaTecnica.Api`: endpoints, middleware, DI y configuración.

Las pruebas viven en `tests/`:

- `PruebaTecnica.UnitTests`: dominio y aplicación.
- `PruebaTecnica.IntegrationTests/Contract`: pipeline HTTP con repositorio fake.
- `PruebaTecnica.IntegrationTests/Integration`: SQL Server 2022 real con Testcontainers.
