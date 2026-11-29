# Requisitos funcionales

| ID | Requisito | Criterio de aceptación | Issue | Estado |
|---|---|---|---|---|
| RF-01 | Listar productos activos. | Dado un cliente, cuando hace `GET /api/productos`, entonces recibe 200 con solo productos activos. | #5 | Implementado |
| RF-02 | Consultar producto por id. | Dado un id inexistente o inactivo, cuando hace `GET /api/productos/{id}`, entonces recibe 404. | #5 | Implementado |
| RF-03 | Crear producto. | Dado un request válido, cuando hace `POST /api/productos`, entonces recibe 201 con `Location` y el producto queda activo con fecha generada por el sistema. | #5 | Implementado |
| RF-04 | Actualizar producto. | Dado un producto activo, cuando hace `PUT /api/productos/{id}`, entonces recibe 200 y no cambian `Activo` ni `FechaCreacion`; si no existe, 404. | #5 | Implementado |
| RF-05 | Eliminación lógica. | Dado un producto activo, cuando hace `DELETE /api/productos/{id}`, entonces recibe 204 y `Activo = 0`; repetir la operación devuelve 404. | #5 | Implementado |
| RF-06 | Consultas solo de activos. | Dado un cliente, cuando lista sin parámetros, entonces solo recibe activos; con `?incluirInactivos=true` y JWT recibe activos e inactivos; sin token, 401. | #5 | Implementado |
| RF-07 | Validación de entrada. | Dado un request inválido, cuando crea o actualiza, entonces recibe 400 con `{ mensaje, errores[] }` (ProblemDetails conserva esos campos y añade metadatos); nombre ≤100, descripción ≤500, precio >0 y derivado de `decimal(18,2)`, stock entero ≥0. | #3, #5 | Implementado |
| RF-08 | Manejo de errores HTTP. | Dado cualquier error controlado, cuando la API responde, entonces usa 200/201/204/400/404/500 sin exponer stack traces ni detalles de SQL Server. | #5 | Implementado |
| RF-09 | Esquema canónico. | Dado un entorno limpio, cuando se ejecuta `database.sql`, entonces crea la base, la tabla y las semillas de forma idempotente. | #4 | Implementado |
| RF-10 | Documentación OpenAPI. | Dado un cliente, cuando abre `/swagger`, entonces ve todos los endpoints documentados. | #5 | Implementado |

## Notas

- RF-06 implementa el parámetro opcional con autenticación; el listado por defecto no cambia.
- RF-07 aplica el máximo de 2 decimales y el rango de `decimal(18,2)` como derivación del tipo de
  dato, no como una regla textual adicional. La respuesta es un `ProblemDetails` con `mensaje` y
  `errores[]`; los metadatos adicionales no rompen el contrato del enunciado.
