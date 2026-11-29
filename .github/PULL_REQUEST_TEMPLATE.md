## Qué cambia

-

## Por qué

<!-- Referencia el issue y la regla de negocio o problema de seguridad que resuelve. -->

Implements: RF-xx, RS-xx

Closes #

## Cómo probar

1.
2.

## Checklist

- [ ] Pruebas unitarias o de integración añadidas o actualizadas
- [ ] `dotnet build` y `dotnet test` pasan en local
- [ ] Colección y environment de Postman actualizados y ejecutados de extremo a extremo (si cambió el contrato HTTP)
- [ ] Sin secretos, credenciales ni cadenas de conexión en el diff
- [ ] OpenAPI/Swagger actualizado si cambió el contrato
- [ ] SonarCloud revisado (sin issues críticos nuevos)
- [ ] Dependencias vulnerables revisadas (`dotnet list package --vulnerable --include-transitive`)
