# Seguridad y requisitos no funcionales

| ID | Requisito | Criterio de aceptación | Issue | Estado |
|---|---|---|---|---|
| RS-01 | Escrituras protegidas con JWT. | Dado un cliente sin token, cuando intenta POST/PUT/DELETE, entonces recibe 401; con token válido, la operación continúa. | #6 | Implementado |
| RS-02 | Endpoint de token seguro. | Dado un usuario válido, cuando solicita un token, entonces valida el hash PBKDF2, devuelve errores genéricos y aplica rate limit. | #6 | Implementado |
| RS-03 | Validación del token. | Dado un token, cuando se valida, entonces se comprueban firma, algoritmo, `iss`, `aud`, `exp` y `nbf`. | #6 | Implementado |
| RS-04 | Cabeceras y transporte seguro. | Dado un cliente, cuando recibe una respuesta, entonces incluye cabeceras de seguridad; fuera de Development/Testing se fuerza HTTPS y HSTS. | #5, #17 | Parcial |
| RS-05 | Secretos y mínimos privilegios. | Dado el repositorio y la base, cuando se despliega, entonces no hay secretos versionados y la API usa un login con permisos mínimos, no `sa`. | #8, #18 | Parcial |
| RS-06 | Consultas parametrizadas. | Dado cualquier acceso a datos, cuando se ejecuta una consulta, entonces usa LINQ/parámetros y no concatenación de SQL. | #4, #5 | Implementado |
| RS-07 | Exposición controlada de Swagger. | Dado el entorno de entrega, cuando se abre Swagger, entonces está disponible porque el enunciado lo exige, con el botón `Authorize` para JWT; en producción se protege o restringe con un flag documentado. | #5, #17 | Parcial |
| RS-08 | Logs sin datos sensibles. | Dado un error, cuando se registra, entonces no se registran secretos ni datos personales; el cliente recibe un mensaje genérico. | #5 | Parcial |
| RS-09 | SAST, SCA y escaneo de secretos. | Dado un push o PR, cuando corre el CI, entonces SonarCloud, SCA y el escaneo de secretos fallan ante hallazgos. | #9, #19 | Parcial |
| RNF-01 | Ejecución local reproducible. | Dado un clon limpio, cuando se ejecuta un solo comando de Compose, entonces la API y la base quedan operativas. | #8 | Implementado |
| RNF-02 | Pruebas contra SQL Server real. | Dado el CI, cuando corre la suite de integración, entonces usa Testcontainers con SQL Server y ejecuta `database.sql`. | #7 | Implementado |

## Notas

- RS-05 y RS-07 son mejoras de seguridad derivadas del perfil de la vacante; el enunciado no las
  exige literalmente y Swagger debe permanecer habilitado para la entrega.
- RS-01, RS-02 y RS-03 se implementaron en la Fase 5 (#6); el botón `Authorize` de Swagger ya está
  configurado y la restricción por entorno queda en #17.
- RS-09 ya cubre SonarCloud y SCA; el escaneo de secretos y el pin de acciones están en #19.
