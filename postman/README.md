# Colección Postman

Colección y environment listos para validar la API sin editar requests. Están pensados para el
evaluador: importar, seleccionar el environment, levantar la aplicación y pulsar **Run collection**.

## Archivos

| Archivo | Uso |
|---|---|
| `PruebaTecnica.postman_collection.json` | 30 requests ordenados por carpeta, con tests automáticos. |
| `PruebaTecnica-Local.postman_environment.json` | `baseUrl`, credenciales demo y ids de apoyo. |

## Importar

1. Abre Postman y selecciona **Import**.
2. Importa los dos archivos de esta carpeta.
3. En el selector de environment elige **PruebaTecnica - Local**.

El environment trae:

| Variable | Valor | Uso |
|---|---|---|
| `baseUrl` | `http://localhost:8080` | URL de la API en Docker Compose. |
| `usuario` | `admin` | Usuario demo de `POST /api/auth/token`. |
| `password` | `Admin123!` | Contraseña demo (marcada como secreta en Postman). |
| `seedProductoId` | `1` | Id de una semilla; cámbialo si tu base usa otro. |
| `productoIdInexistente` | `999999` | Id usado para el caso 404. |

El token y el id del producto creado se guardan automáticamente como variables de colección.

## Ejecutar

1. Levanta la aplicación con `docker compose up -d --build` y espera a que `api` esté arriba.
2. En Postman, abre la colección y pulsa **Run**.
3. Ejecuta las carpetas `00` a `05` en orden.
4. La carpeta `06 · Rate limit` se ejecuta aparte, después de 60 segundos sin llamar a
   `/api/auth/token` (ver más abajo).

### Orden y resultado esperado

| Carpeta | Qué valida | Resultado |
|---|---|---|
| `00 · Health` | Disponibilidad | `200` con `status: ok` |
| `01 · Autenticación` | Token, credenciales inválidas y escritura sin token | `200`, `401`, `401` |
| `02 · Lecturas` | Listado, consulta por id y 404 | `200` solo activos, `200`, `404` |
| `03 · Escrituras (JWT)` | Crear, actualizar y eliminar | `201` + `Location`, `200`, `204` |
| `04 · Verificación de eliminación lógica` | Efecto del soft delete y RF-06 | `404`, ausencia en el listado, `401` sin token y `200` con inactivos |
| `05 · Validaciones` | Reglas del enunciado y `decimal(18,2)` | `400` con `mensaje` y `errores[]` |
| `06 · Rate limit` | 10 solicitudes por minuto en el token | 10×`401` y la 11.ª `429` |

Cada request incluye tests de estado, cuerpo y cabeceras. En el **Test Results** del Runner se ve
cuántos pasaron.

## Rate limit

El endpoint `POST /api/auth/token` permite **10 solicitudes por minuto por IP**. Las carpetas `00` a
`05` ya consumen parte de la ventana (token, credenciales inválidas y validaciones no, porque estas
últimas no llaman al endpoint de token; el consumo real es 2 solicitudes).

- Para la evidencia limpia: espera 60 segundos y ejecuta **solo** `06 · Rate limit`.
- En una ventana limpia, los intentos `01/11` a `10/11` devuelven `401` y `11/11` devuelve `429`.
- Si ejecutas la colección completa, los primeros intentos de `06` pueden devolver `429` porque la
  ventana ya estaba consumida; el request `11/11` siempre debe devolver `429`.

## Solución de problemas

| Síntoma | Causa probable | Acción |
|---|---|---|
| `ECONNREFUSED` | La API no está arriba | `docker compose ps` y `docker compose logs api` |
| `401` en escrituras | No se ejecutó `01 · Obtener token` | Ejecuta la carpeta `01` o el Runner completo |
| `404` en `02 · Obtener producto por id` | El id de la semilla no es `1` | Ajusta `seedProductoId` en el environment |
| `429` en `01 · Obtener token` | Ventana de rate limit agotada | Espera 60 segundos y reintenta |
| `404` en `03 · Actualizar producto` | No se ejecutó `03 · Crear producto` | Ejecuta la colección en orden |

## Nota de seguridad

Las credenciales del environment son las demo del repositorio (`admin` / `Admin123!`) y ya están
documentadas en el README. No guardes tokens reales en el environment ni subas capturas con secretos
de producción. Para evidencias, oculta el valor completo del JWT.

## Verificación

La colección se ejecutó contra el Compose local con Newman 6.2.3:

- Carpetas `00`–`05`: 19 requests y 57 assertions aprobadas.
- Carpeta `06`: 11 requests y 12 assertions aprobadas, con `429` en el intento `11/11`.
