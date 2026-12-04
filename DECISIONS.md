# Decisiones de Diseño, Arquitectura y Uso de IA

Documento vivo que consolida el planteamiento, modelo de datos, reglas de negocio, trade-offs técnicos y el registro real de uso de IA durante el desarrollo.

---

## 1. Planteamiento y descomposición del problema
*(Completado en fase PO + Analista a partir de `openspec/`)*

- **Objetivo del MVP:** ...
- **Módulos priorizados:** Catálogo, Inventario (Kardex), Compras, Ventas.
- **Fuera de alcance deliberado:** Autenticación, multitenancy, mensajería distribuida, despliegue cloud.

---

## 2. Esquema de datos
*(Completado en fase Arquitecto)*

### Entidades y relaciones
- ...

### Diagrama ER
```mermaid
erDiagram
    %% Se completará con el esquema aprobado en openspec/
```

---

## 3. Reglas de negocio implementadas
*(Trazabilidad directa con `openspec/specs/` y pruebas automatizadas)*

| ID | Regla de negocio | Dónde se aplica | Test que la verifica |
| :--- | :--- | :--- | :--- |
| RN-01 | *(Pendiente)* | | |

---

## 4. Decisiones técnicas importantes (ADR resumidos)

| Decisión | Por qué se eligió | Alternativas descartadas |
| :--- | :--- | :--- |
| Spec-Driven Development (OpenSpec) + flujo multiagente | Trazabilidad entre negocio, arquitectura y código; optimización de tokens por complejidad de tarea. | Prompting ad-hoc sin especificaciones versionadas. |
| *(Más decisiones en fase Arquitecto)* | | |

---

## 5. Supuestos de negocio
- Moneda única (sin multimoneda ni tasas de cambio).
- Una sola bodega / almacén lógico.
- *(Agregar supuestos aprobados en fase PO)*

---

## 6. Uso de IA (criterio, revisión y errores detectados)

### Estrategia de delegación y enrutamiento de modelos
Se estructuró un flujo multiagente con aprobación humana (*Human-in-the-Loop*) en cada puerta de fase:
- **PO / Analista / Arquitecto** (modelos de alto razonamiento): planteamiento, HUs, invariantes y diseño de datos.
- **Implementador** (enrutamiento por complejidad de subtarea): lógica core y transacciones en nivel intermedio; boilerplate, DTOs y UI simple en nivel ligero.
- **QA / Test Runner**: pruebas automatizadas sobre reglas críticas y casos borde.

### Registro real: qué delegué, qué revisé y en qué se equivocó la IA

| Fase / Fecha | Qué delegué a la IA | Qué revisé manualmente | En qué se equivocó la IA y cómo se corrigió |
| :--- | :--- | :--- | :--- |
| *(Se registrará durante el desarrollo real)* | | | |
