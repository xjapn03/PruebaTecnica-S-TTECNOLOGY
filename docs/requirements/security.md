# Seguridad y requisitos no funcionales

| ID | Requisito | Criterio de aceptación | Issue | Estado |
|---|---|---|---|---|
| RS-01 | Escrituras protegidas con JWT. | Dado un cliente sin token, cuando intenta POST/PUT/DELETE, entonces recibe 401; con token válido, la operación continúa. | #6 | Implementado |
| RS-02 | Endpoint de token seguro. | Dado un usuario válido, cuando solicita un token, entonces valida el hash PBKDF2, devuelve errores genéricos y aplica rate limit. | #6 | Implementado |
| RS-03 | Validación del token. | Dado un token, cuando se valida, entonces se comprueban firma, algoritmo, `iss`, `aud`, `exp` y `nbf`. | #6 | Implementado |
| RS-04 | Cabeceras y transporte seguro. | Dado un cliente, cuando recibe una respuesta, entonces incluye cabeceras de seguridad; por defecto, fuera de Development/Testing se fuerza HTTPS y HSTS, y el Compose local lo desactiva explícitamente con `Security__RequireHttps=false`. | #5, #17 | Implementado |
| RS-05 | Secretos y mínimos privilegios. | Dado el repositorio y la base, cuando se despliega, entonces no hay secretos versionados y la API usa un login con permisos mínimos, no `sa`. | #8, #18 | Implementado |
| RS-06 | Consultas parametrizadas. | Dado cualquier acceso a datos, cuando se ejecuta una consulta, entonces usa LINQ/parámetros y no concatenación de SQL. | #4, #5 | Implementado |
| RS-07 | Exposición controlada de Swagger. | Dado el entorno de entrega, cuando se abre Swagger, entonces está disponible porque el enunciado lo exige, con el botón `Authorize` para JWT; en producción se protege o restringe con un flag documentado. | #5, #17 | Implementado |
| RS-08 | Logs sin datos sensibles. | Dado un error, cuando se registra, entonces no se registran secretos ni datos personales; el cliente recibe un mensaje genérico. | #5 | Implementado |
| RS-09 | SAST, SCA y escaneo de secretos. | Dado un push o PR, cuando corre el CI, entonces SonarCloud, SCA y el escaneo de secretos fallan ante hallazgos. | #9, #19 | Implementado |
| RNF-01 | Ejecución local reproducible. | Dado un clon limpio, cuando se ejecuta un solo comando de Compose, entonces la API y la base quedan operativas. | #8 | Implementado |
| RNF-02 | Pruebas contra SQL Server real. | Dado el CI, cuando corre la suite de integración, entonces usa Testcontainers con SQL Server y ejecuta `database.sql`. | #7 | Implementado |
| RNF-03 | Validación manual reproducible. | Dado un evaluador, cuando importa la colección Postman y su environment, entonces ejecuta token, CRUD, validaciones, `401` y rate limit sin editar requests. | — | Implementado |
| RNF-04 | Entrega continua verificable. | Dado un tag `v*`, cuando corre el workflow, entonces publica imágenes en GHCR, artefactos de pruebas/Newman y un release con evidencias. | — | Implementado |

## Notas

- RS-04 se implementa con `AllowedHosts` por entorno, `Security:RequireHttps` y HSTS; el Compose
  local usa HTTP y deja TLS a un proxy inverso, por lo que el flag se desactiva explícitamente.
- RS-05 usa `pruebatecnica_app` con `SELECT`, `INSERT` y `UPDATE` sobre `dbo.Productos` y
  `DENY DELETE`; `sa` queda solo para `db-init`. `TrustServerCertificate=True` es local.
- RS-07 mantiene Swagger habilitado para la entrega y añade `Security:EnableSwagger` para ocultarlo.
- RS-08 registra la excepción y la ruta; no registra cuerpos de solicitud ni credenciales. El cliente
  recibe un mensaje genérico.
- RS-09 cubre SonarCloud, SCA, Gitleaks, CodeQL y actions fijadas por SHA; Dependabot mantiene
  las actions actualizadas.
- RNF-03 se entrega con `postman/` (colección + environment) y las capturas de
  `docs/evidence/`; no sustituye la suite automatizada.
- RNF-04 publica `ghcr.io/xjapn03/pruebatecnica-api` y `pruebatecnica-dbinit`, además de TRX,
  cobertura HTML, reporte Newman y digests en cada tag `v*`.
