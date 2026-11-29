# Requisitos — PruebaTecnica

Este directorio es la fuente versionada de requisitos de la prueba técnica. Cada fila tiene un
identificador estable, un criterio de aceptación verificable, el issue que lo implementa y su estado.

## Convención

- `RF-xx`: requisito funcional.
- `RS-xx`: requisito de seguridad.
- `RNF-xx`: requisito no funcional.
- Estados: `Implementado`, `Parcial`, `Planificado`, `Decisión abierta`.
- Los criterios se escriben como `Dado… cuando… entonces…` en una sola línea.

## Índice

- [Requisitos funcionales](functional.md)
- [Seguridad y no funcionales](security.md)

## Decisiones y desviaciones

1. **RF-06 — inactivos**: implementado con `?incluirInactivos=true`; el parámetro exige JWT y, sin
   él, el listado sigue mostrando solo productos activos. El acceso a `GET /{id}` no cambia y un
   producto inactivo sigue devolviendo 404.
2. **Zona horaria**: el enunciado usa `GETDATE()`. La implementación usa UTC
   (`GETUTCDATE()` y `DateTime.UtcNow`) para evitar ambigüedad horaria; es una desviación consciente
   y está documentada en el README.
3. **Semillas**: se alinearon con el enunciado: Laptop Lenovo 2.500.000/10, Mouse Logitech
   85.000/25 y Teclado Mecánico 250.000/15.
4. **Precio**: la regla textual solo exige `> 0`. El máximo de 2 decimales y el rango de
   `decimal(18,2)` son **derivados del tipo de dato**, no una regla textual adicional del enunciado.
5. **Swagger**: el enunciado exige Swagger habilitado. Se mantiene disponible en la entrega y se
   controla con `Security:EnableSwagger` para ocultarlo en producción si se requiere.
6. **Validación manual**: se entrega `postman/` con una colección ordenada y un environment con las
   credenciales demo; RNF-03 exige que el flujo se ejecute sin editar requests. Las capturas viven en
   `docs/evidence/` y no incluyen secretos.
7. **Entrega continua**: RNF-04 publica imágenes en GHCR, TRX, cobertura HTML y reporte Newman; el
   release se crea con un tag `v*` y no despliega a un servidor.
8. **Superficie de red**: SQL Server se publica solo en `127.0.0.1:1433` y `ForwardedHeaders` solo
   acepta `X-Forwarded-*` desde loopback o desde las IPs de `Security:KnownProxies`.
9. **Hashing**: PBKDF2-SHA256 exige un mínimo de 600.000 iteraciones al verificar y al arrancar.

## Trazabilidad

Cada issue de fase referencia los IDs con una línea `Implements:`. El issue #15 es el resumen de
entrega y contiene las fases y los issues de hardening como sub-issues.
