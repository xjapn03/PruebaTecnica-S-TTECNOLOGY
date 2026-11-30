# Evidencias de ejecución

Todas las capturas corresponden a una ejecución real sobre `docker compose` con SQL Server 2022.
Ninguna captura muestra tokens completos, contraseñas ni cadenas de conexión.

## Autenticación y CRUD

| Token JWT | Listado de productos activos |
|:--:|:--:|
| <a href="01-postman-token.png"><img src="01-postman-token.png" width="400" alt="Token JWT emitido"></a><br>**Token JWT** · `200 OK`, `tokenType: Bearer`, `expiresIn: 3600`. El token aparece redactado. | <a href="02-postman-listar.png"><img src="02-postman-listar.png" width="400" alt="Listado de productos activos"></a><br>**Listado** · devuelve las tres semillas con `activo: true`. |
| <a href="03-postman-crear.png"><img src="03-postman-crear.png" width="400" alt="Creación de producto"></a><br>**Creación** · `201 Created`, cabecera `Location` e id generado. | <a href="04-postman-actualizar.png"><img src="04-postman-actualizar.png" width="400" alt="Actualización de producto"></a><br>**Actualización** · `200 OK` con nombre, precio y stock actualizados. |

## Eliminación lógica

| DELETE en la API | Fila preservada en SQL Server |
|:--:|:--:|
| <a href="05-postman-eliminar.png"><img src="05-postman-eliminar.png" width="400" alt="Eliminación lógica"></a><br>**DELETE** · `204 No Content`; el `GET` posterior devuelve `404`. | <a href="11-db-soft-delete.png"><img src="11-db-soft-delete.png" width="400" alt="Fila preservada con Activo cero"></a><br>**SQL Server** · la fila permanece con `Activo = 0`. |

## Validación y seguridad

| Validación `400` | Escritura sin token `401` |
|:--:|:--:|
| <a href="06-postman-validacion-400.png"><img src="06-postman-validacion-400.png" width="400" alt="Error de validación 400"></a><br>**Validación** · `400` con `mensaje` y `errores[]` del enunciado. | <a href="07-postman-401.png"><img src="07-postman-401.png" width="400" alt="Escritura sin token"></a><br>**Autorización** · `401` con `WWW-Authenticate: Bearer`. |

| Rate limit |
|:--:|
| <a href="08-postman-429.png"><img src="08-postman-429.png" width="800" alt="Rate limit 429"></a><br>**Rate limit** · diez intentos `401` y `429 Too Many Requests` en el intento `11/11`. |

## Operación y calidad

| Swagger UI | Docker Compose |
|:--:|:--:|
| <a href="09-swagger-authorize.png"><img src="09-swagger-authorize.png" width="400" alt="Swagger UI con Authorize"></a><br>**Swagger** · esquema Bearer y botón `Authorize` en `/swagger`. | <a href="10-docker-compose-ps.png"><img src="10-docker-compose-ps.png" width="400" alt="Servicios de Docker Compose"></a><br>**Compose** · `sqlserver` healthy, `db-init` con exit 0 y `api` arriba. |
| <a href="12-tests-125.png"><img src="12-tests-125.png" width="400" alt="Suite completa de pruebas"></a><br>**Pruebas** · 125 pruebas aprobadas. | <a href="13-ci-checks.png"><img src="13-ci-checks.png" width="400" alt="Checks del PR en verde"></a><br>**CI** · Build/Test, Sonar, Docker, Gitleaks y CodeQL en verde. |
