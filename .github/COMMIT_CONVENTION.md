# Convención de Commits y Ramas

Usamos **Conventional Commits** para mantener un historial limpio, trazable y progresivo:

## Formato
```text
<tipo>(<alcance>): <descripción breve en imperativo>
```

## Tipos permitidos
- `feat`: Nueva funcionalidad o historia de usuario (`feat(purchases): confirm purchase order with stock ledger entry`)
- `fix`: Corrección de error (`fix(sales): prevent negative stock under concurrent requests`)
- `test`: Pruebas automatizadas (`test(inventory): add unit tests for weighted average cost`)
- `docs`: Documentación, OpenSpec o `DECISIONS.md` (`docs(openspec): add proposal and HUs for MVP`)
- `refactor`: Refactorización sin cambio de comportamiento
- `chore`: Configuración, CI, governance, dependencias

## Ramas sugeridas
- `main`: Rama estable y evaluable en cualquier momento.
- `feat/<change-id>`: Ramas cortas por módulo o HU (mergeadas con PR limpio).
- `chore/<tema>`: Configuración de tooling, CI o governance.
