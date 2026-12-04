# AGENTS.md — Reglas Globales del Proyecto (Siesa Business)

Este archivo define las restricciones obligatorias que todo agente (Orquestador, PO, Analista, Arquitecto, Implementador y QA) debe respetar al trabajar en este repositorio.

## 1. Contexto y Stack Obligatorio
- **Dominio:** Sistema de inventario, compras y ventas usable desde el navegador (Prueba técnica Siesa Business).
- **Backend:** `.NET 10` (C#, Web API).
- **Frontend:** `React` + `TypeScript`.
- **Base de datos:** `PostgreSQL`.
- **Ejecución:** 100% local siguiendo los pasos del `README.md` (Docker opcional para PostgreSQL).

## 2. Fuera de Alcance Explícito (Non-Goals)
No implementar salvo decisión explícita documentada en `DECISIONS.md`:
- Autenticación / autorización de usuarios.
- Multiempresa / multitenancy.
- Eventos distribuidos o mensajería (RabbitMQ, Kafka, etc.).
- Despliegue en la nube.

## 3. Flujo Spec-Driven Development (OpenSpec)
1. **Ningún agente escribe código de producción sin una spec aprobada** en `openspec/changes/<cambio>/`.
2. Todo cambio pasa por las fases: `PO (proposal)` -> `Analista (HUs y specs)` -> `Arquitecto (design y restricciones)` -> `Aprobación humana` -> `Implementador (tasks + código)` -> `QA (tests y verificación)`.
3. Cada decisión técnica relevante o error detectado en la IA debe registrarse en `DECISIONS.md`.

## 4. Reglas de Calidad y Gobernanza
- **Commits:** Seguir `.github/COMMIT_CONVENTION.md` (Conventional Commits) y mantener commits pequeños y progresivos por HU/subtarea.
- **Integridad de negocio:** Las operaciones que alteran inventario (compras, ventas, anulaciones) deben ejecutarse en transacciones atómicas en PostgreSQL y mantener trazabilidad de movimientos (Stock Ledger).
- **Sin deuda oculta:** Nunca silenciar errores ni omitir pruebas de reglas críticas.
- **Idioma:** Todo OpenSpec (`openspec/`), `DECISIONS.md` y `README.md` se redactan en **español**. Todo el desarrollo (código backend/frontend, UI/etiquetas/mensajes del sistema, tablas/columnas SQL, endpoints, pruebas automatizadas y mensajes de commit) se escribe totalmente en **inglés**.

## 5. Estrategia de Enrutamiento de Modelos (Optimización de Tokens)
Al descomponer HUs en `tasks.md`, etiquetar cada subtarea con el nivel de modelo óptimo:
- `[TIER: HIGH | Opus / Pro]` — Análisis de dominio, modelado de datos, arquitectura, concurrencia, revisión crítica.
- `[TIER: MEDIUM | Sonnet / Standard]` — Lógica de negocio backend, transacciones EF Core/SQL, flujos frontend con estado, diseño de casos de prueba.
- `[TIER: LOW | Haiku / Flash]` — Scaffolding, DTOs, mapeos, componentes UI simples, estilos, seeds, ejecución de comandos y formateo.
