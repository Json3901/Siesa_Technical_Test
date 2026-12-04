# OpenSpec — Guía Operativa para Agentes

## Estructura de directorios
```text
openspec/
├── project.md          # Contexto global, stack y non-goals
├── AGENTS.md           # Este documento (flujo OpenSpec)
├── specs/              # Especificaciones aprobadas y vigentes (fuente de verdad)
├── changes/            # Cambios en curso (<change-id>/)
│   └── <change-id>/
│       ├── proposal.md # Generado por Agente PO
│       ├── specs/      # HUs y criterios Given/When/Then (Agente Analista)
│       ├── design.md   # Modelo de datos, contratos y restricciones (Agente Arquitecto)
│       └── tasks.md    # Subtareas con enrutamiento de modelo (Agente Implementador)
└── templates/          # Plantillas estándar
```

## Puertas de Aprobación (Human-in-the-Loop)
1. **Gate 1 (Alcance):** El humano aprueba `proposal.md` + `specs/` antes de diseñar arquitectura.
2. **Gate 2 (Arquitectura y Datos):** El humano aprueba `design.md` (esquema PostgreSQL, API, restricciones) antes de escribir código.
3. **Gate 3 (Verificación):** El Agente QA ejecuta pruebas automatizadas y valida todos los criterios de aceptación antes de cerrar el PR/cambio.
