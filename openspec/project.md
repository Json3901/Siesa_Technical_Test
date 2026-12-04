# OpenSpec Project — Siesa Business (Inventario, Compras y Ventas)

## Propósito
Construir un sistema web local, robusto y bien modelado para gestionar **inventario, compras y ventas**, priorizando integridad de reglas de negocio, claridad de arquitectura y pruebas automatizadas.

## Stack Técnico Obligatorio
- **Backend:** `.NET 10` (Web API)
- **Frontend:** `React` + `TypeScript`
- **Base de datos:** `PostgreSQL`
- **Ejecución:** Local reproducible desde `README.md` (Docker opcional)

## Restricciones de Alcance (Non-Goals)
- Sin autenticación ni control de roles.
- Sin multiempresa / multitenancy.
- Sin mensajería asíncrona ni eventos distribuidos.
- Sin despliegue en nube.

## Criterios de Evaluación (Rúbrica Siesa)
1. **30%** — Sistema funcionando y reglas de negocio correctas.
2. **20%** — Planteamiento y esquema de datos.
3. **20%** — Arquitectura y calidad del código.
4. **10%** — Pruebas automatizadas.
5. **10%** — Criterio en el uso de la IA.
6. **10%** — Claridad del documento de decisiones y de la exposición.

## Convenciones OpenSpec
- Toda funcionalidad nueva nace en `openspec/changes/<change-id>/`.
- Cada cambio contiene `proposal.md`, `design.md`, `specs/*.md` y `tasks.md`.
- Cuando un cambio se completa y pasa QA, sus specs se consolidan en `openspec/specs/` y las decisiones clave se reflejan en `DECISIONS.md`.
