# Design: <Nombre del Cambio>

- **Change ID:** `<kebab-case-id>`
- **Autor:** Agente Arquitecto
- **Estado:** `draft | approved`

## 1. Esquema de Datos (PostgreSQL)
- Tablas, claves primarias/foráneas, índices, constraints (`CHECK`, `UNIQUE`), precisión decimal (`NUMERIC(18,2)` / `NUMERIC(18,4)`).

```mermaid
erDiagram
```

## 2. Arquitectura y Estructura de Carpetas
- Capas / slices en `.NET 10`
- Estructura en `React + TypeScript`

## 3. Contratos API
- Endpoints, payloads, códigos HTTP y manejo de errores (`ProblemDetails`).

## 4. Restricciones para el Implementador
- Transacciones obligatorias, control de concurrencia, validaciones prohibidas de omitir.

## 5. Alternativas Consideradas y Trade-offs
- Qué se descartó y por qué (alimenta `DECISIONS.md`).
