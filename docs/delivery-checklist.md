# Checklist de entrega

Verificación final del repositorio antes de `develop -> main`.

## 1. Calidad y pruebas

- [x] `dotnet build -c Release`: 0 warnings, 0 errors.
- [x] 125 pruebas: 72 unitarias, 36 de contrato y 17 de integración con SQL Server 2022.
- [x] Quality gate de SonarCloud en verde en todos los PR.
- [x] `dotnet list package --vulnerable --include-transitive` sin dependencias vulnerables.
- [x] Gitleaks sobre el historial sin hallazgos; CodeQL para C# en verde.
- [x] Actions de GitHub fijadas por SHA; Dependabot las mantiene actualizadas.

## 2. Ejecución reproducible

- [x] `cp .env.example .env` y completar `MSSQL_SA_PASSWORD`, `MSSQL_APP_PASSWORD` y `Security__JwtKey`.
- [x] `docker compose up -d --build` deja `sqlserver` healthy, `db-init` con exit 0 y `api` arriba.
- [x] `GET /health` devuelve 200 y `GET /swagger/index.html` devuelve 200.
- [x] `POST /api/auth/token` con `admin` / `Admin123!` devuelve un JWT.
- [x] `POST /api/productos` con token devuelve 201 y `Location`.
- [x] `DELETE /api/productos/{id}` devuelve 204; el `GET` posterior devuelve 404 y la fila conserva `Activo = 0`.
- [x] `docker compose down -v` no deja contenedores ni volumen.
- [x] `postman/PruebaTecnica.postman_collection.json` y `postman/PruebaTecnica-Local.postman_environment.json` importan sin errores.
- [x] La colección se ejecuta en orden (`00`–`05`) sin editar requests y guarda `productoId` automáticamente.
- [x] La carpeta `06 · Rate limit` devuelve 429 al agotar la ventana de 10 solicitudes por minuto.

## 3. Validación manual y evidencias

- [x] `postman/README.md` documenta importación, orden, resultados y solución de problemas.
- [x] Capturas 01–13 añadidas a `docs/evidence/` con los nombres exactos.
- [x] Galería completa en `docs/evidence/README.md` y muestra de evidencias en el README.
- [x] Ninguna captura muestra tokens completos, contraseñas ni cadenas de conexión.

## 4. Seguridad

- [x] Sin secretos versionados; `.env` está en `.gitignore`.
- [x] JWT HS256 con `iss`, `aud`, `exp`, `nbf`, firma y `ValidAlgorithms` estricto.
- [x] Rate limit de 10 solicitudes por minuto en `/api/auth/token`.
- [x] PBKDF2-SHA256 con mínimo 600.000 iteraciones; el arranque rechaza hashes más débiles.
- [x] `AllowedHosts` por entorno, HTTPS/HSTS configurable, Swagger con flag y `ForwardedHeaders` solo desde proxies conocidos.
- [x] SQL Server publicado solo en `127.0.0.1:1433`.
- [x] Login de aplicación `pruebatecnica_app` con `SELECT`, `INSERT` y `UPDATE` sobre `dbo.Productos` y `DENY DELETE`; `sa` solo para `db-init`.
- [x] 500 genérico sin stack traces ni detalles de SQL Server.
- [x] Gitleaks con allowlist explícita para credenciales demo y fixtures de prueba.

## 5. Entrega continua

- [x] El CI publica `test-results` (TRX), `coverage`, `coverage-report` (HTML) y `newman-report`.
- [x] El job `newman-e2e` levanta el Compose, espera `/health` y ejecuta la colección completa.
- [x] `docker-compose.release.yml` usa imágenes de GHCR y pasa `docker compose config`.
- [x] `publish-images` publica la API y `db-init` en GHCR con SBOM y provenance.
- [x] El job `release` adjunta evidencias, cobertura, Newman, Compose y digests en cada tag `v*`.
- [x] Tag `v1.0.1` creado; release con imágenes y artefactos publicado.
- [x] Packages de GHCR públicas (`pruebatecnica-api` y `pruebatecnica-dbinit`).

## 6. Trazabilidad

- [x] Requisitos RF/RS/RNF en `docs/requirements/` con issue y estado.
- [x] Épica #15 con fases, PRs y hardening.
- [x] Decisiones y desviaciones registradas: RF-06 con JWT, zona horaria, semillas, precio, Swagger, Postman y CD.

## 7. Pull requests

| Fase | PR | Tema |
|---|---|---|
| 0 | #11 | Bootstrap, arquitectura y CI |
| 1 | #12 | Dominio y pruebas |
| 2 | #13 | Application y validación |
| 3 | #14 | Infrastructure y `database.sql` |
| 4 | #16 | API, ProblemDetails y Swagger |
| 5 | #20 | JWT y rate limit |
| 6 | #21 | Testcontainers con SQL Server 2022 |
| 7 | #22 | Docker, `db-init` y Compose |
| 8 | #11 | SonarCloud y gate de dependencias (incluido en el bootstrap) |
| 9 | #25 | Documentación final y checklist |
| Fix | #27 | Semillas alineadas al enunciado |
| Release | #26 | `develop` → `main` (fusionado; tag `v1.0.0`) |
| Entrega | #28 | Colección Postman, environment y evidencias |
| Entrega continua | #29 | Artefactos TRX/cobertura/Newman, GHCR y releases |
| Hardening | #40 | Dependabot, actions por SHA y guard de Sonar |
| Requisito | #41 | RF-06: listado autenticado de inactivos |
| Seguridad | #42 | PBKDF2 600k, proxies de confianza y SQL local |
| Evidencia | #43 | Sonar sobre `Program.cs`, capturas y conteos v1.0.1 |

Los PR de las fases 0–9, el fix de semillas, la entrega Postman y el pipeline de release (#29) se
fusionaron con checks verdes. Los PR #40–#43 añadieron hardening, RF-06, seguridad y evidencias;
`develop` se fusionó a `main` y se creó el tag `v1.0.1` con imágenes, cobertura HTML y reporte Newman.

## 8. Decisiones conscientes

- RF-06 (`?incluirInactivos=true`) se implementó como lectura autenticada; el listado por defecto
  sigue mostrando solo activos y `GET /{id}` mantiene el 404 para inactivos.
- El Compose local sirve HTTP en `8080` con `Security__RequireHttps=false`; en producción TLS se
  termina en un proxy inverso o se habilita el flag con un certificado válido.
- `TrustServerCertificate=True` es una comodidad local; producción usa un certificado confiable y
  `Encrypt=True;TrustServerCertificate=False`.
- La colección Postman usa las credenciales demo (`admin` / `Admin123!`) en el environment y guarda
  el JWT y el id creado en variables de colección; no se versionan tokens reales.
- Las capturas se guardan en `docs/evidence/` y la galería está integrada en el README.
- La entrega continua publica imágenes en GHCR, artefactos y un release por tag; no despliega a un
  servidor porque la prueba no define un entorno destino.
- `latest` se publica solo desde `main`; los tags `v*` generan versiones semver y releases.
