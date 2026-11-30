# CI/CD, releases y flujo de trabajo

El workflow `.github/workflows/ci.yml` se ejecuta en cada Pull Request, en `main` y `develop`, y en
los tags `v*`.

| Job | Cuándo | Qué hace |
|---|---|---|
| `build-test-sonar` | Siempre | Compila, ejecuta las 125 pruebas, genera TRX y cobertura, publica SonarCloud y falla ante dependencias vulnerables. |
| `docker-build` | Siempre | Construye las imágenes de la API y de `db-init` y valida los dos Compose. |
| `newman-e2e` | Siempre | Levanta el stack con Compose, espera `/health` y ejecuta la colección Postman completa con Newman. |
| `publish-images` | Push a `main` o tag `v*` | Publica `pruebatecnica-api` y `pruebatecnica-dbinit` en GHCR con SBOM y provenance. |
| `release` | Tag `v*` | Crea el release de GitHub y adjunta evidencias, cobertura y digests. |

Gitleaks (`.github/workflows/secrets.yml`) y CodeQL (`.github/workflows/codeql.yml`) cubren el
análisis de secretos y de código. Todas las actions están fijadas por SHA y Dependabot las mantiene
actualizadas.

## Artefactos

Cada ejecución de `ci.yml` publica:

| Artefacto | Contenido |
|---|---|
| `test-results` | Resultados TRX de unitarias, contrato e integración. |
| `coverage` | Cobertura OpenCover usada por SonarCloud. |
| `coverage-report` | Reporte HTML completo y resumen de cobertura. |
| `newman-report` | Resultado de la colección Postman en JSON y HTML. |
| `image-digests` | Digests de las imágenes publicadas en GHCR. |

Se descargan desde la pestaña **Actions** del workflow o desde el release.

## Imágenes y release

En cada push a `main` y en cada tag `v*` se publican:

- `ghcr.io/xjapn03/pruebatecnica-api`
- `ghcr.io/xjapn03/pruebatecnica-dbinit`

Tags de imagen: `main`, `latest` y `sha-<commit>` en cada push a `main`; `1.0.1`, `1.0`, `latest` y
`sha-<commit>` en tags de release.

Para crear un release:

```bash
git tag -a v1.0.1 -m "PruebaTecnica v1.0.1"
git push origin v1.0.1
```

El workflow crea el release con notas generadas y adjunta el paquete de evidencias
(`release-evidence-v1.0.1.tar.gz`), `docker-compose.release.yml`, el reporte Newman, el reporte HTML
de cobertura (`coverage-report-v1.0.1.zip`) y los digests de las imágenes.

Para levantar la versión publicada:

```bash
IMAGE_TAG=1.0.1 docker compose -f docker-compose.release.yml up -d
```

El Compose de release usa las imágenes de GHCR en lugar de compilar localmente. Release actual:
[`v1.0.1`](https://github.com/xjapn03/PruebaTecnica-S-TTECNOLOGY/releases/tag/v1.0.1).

## Estrategia de ramas

GitFlow ligero: `feature/*` hacia `develop` y `develop` hacia `main` mediante Pull Request.

- `main` y `develop` están protegidas: no se permite push directo.
- Los commits siguen Conventional Commits en inglés.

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

La lista de verificación final está en [`delivery-checklist.md`](delivery-checklist.md).
