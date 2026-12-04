# Decisiones de Diseño, Arquitectura y Uso de IA

Documento vivo que consolida el planteamiento, modelo de datos, reglas de negocio, trade-offs técnicos y el registro real de uso de IA durante el desarrollo.

---

## 1. Planteamiento y descomposición del problema
*(Completado en fase PO + Analista a partir de `openspec/`)*

- **Objetivo del MVP:** ...
- **Módulos priorizados:** Catálogo, Inventario (Stock Ledger), Compras, Ventas.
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
| **Stock Ledger** como nombre del libro de movimientos de inventario (en lugar de "Kardex"), con un enumerado cerrado `StockMovementType` (`PurchaseIn`, `PurchaseCancelOut`, `SaleOut`, `SaleCancelIn`, `AdjustmentIn`, `AdjustmentOut`). *Decisión propia (no sugerida por la IA).* | Es el término estándar en inglés, que es el idioma del código; evita mezclar "Kardex" con nombres en inglés en tablas, clases y endpoints. El enumerado cerrado impide tipos de movimiento libres y hace verificables los efectos de cada tipo sobre stock y costo (RN-11). | Mantener "Kardex" (mezcla de idiomas en el código); tipo de movimiento como texto libre (sin garantía de integridad). |
| **Política de idioma:** código, UI, mensajes del sistema, tablas/columnas SQL, endpoints, pruebas, nombres de archivo y commits en **inglés**; OpenSpec (`openspec/`), `DECISIONS.md` y `README.md` en **español**. *Decisión propia.* | El código y su historial quedan en el idioma técnico estándar; la documentación funcional queda en el idioma del negocio y del equipo evaluador. | Todo en español (nombres de código inconsistentes con librerías y frameworks); todo en inglés (dificulta la revisión funcional del negocio). |
| Documento de decisiones nombrado `DECISIONS.md` (el enunciado propone `DECISIONES.md` solo como ejemplo). *Decisión propia.* | Coherente con la política de nombres de archivo en inglés. | `DECISIONES.md`. |
| Se rechaza (400) un mismo producto repetido en varias líneas de una compra o venta. | Fusionar líneas con costos distintos obligaría al sistema a decidir en silencio qué costo usar, alterando el costo promedio sin que el usuario lo vea. | Fusionar automáticamente las líneas; permitir líneas repetidas. |
| Costo en ajustes y anulaciones: las entradas (`PurchaseIn`, `SaleCancelIn`, `AdjustmentIn`) recalculan el costo promedio ponderado; las salidas (`SaleOut`, `PurchaseCancelOut`, `AdjustmentOut`) no lo modifican y se registran al costo vigente o al costo original del documento (RN-05, RN-11, RN-12). | Método de costo promedio ponderado móvil, simple de explicar y de probar. | Recalcular el promedio en salidas (no es correcto para el promedio ponderado); FIFO/LIFO (fuera del alcance de 24 h). |
| **Priorizar por incrementos demostrables en lugar de recortar alcance** (P1 catálogo → compras → ventas → consultas; P2 anulaciones; P3 ajustes). Ver §6 de `proposal.md`. | El enunciado valora más algo pequeño que funcione bien que algo grande a medias. Cada incremento cierra con código, pruebas y commit, de modo que en cualquier momento hay un sistema funcionando y lo no alcanzado queda declarado como pendiente. | Recortar HU de la spec desde el inicio (pierde el diseño completo del dominio); implementar por capas (toda la BD, luego toda la API, luego todo el frontend), que no deja nada demostrable hasta el final. |
| Consulta de compras y ventas como HU propias (HU-10, HU-11) y datos semilla para la demo. | Sin lista y detalle de documentos no hay dónde anular ni cómo verificar los precios congelados; sin semilla, la demo arranca vacía. | Dejar la consulta implícita en las HU de registro. |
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
| Fase PO / Analista | Redacción de `proposal.md` y de las HU-01 a HU-09 con criterios Given/When/Then. | Revisión de las specs contra el enunciado y entre sí. | Códigos HTTP ambiguos (`409 / 422`) en el ajuste de salida → se fijó `409`. Redacción confusa sobre líneas duplicadas → se reescribió la regla explícita de rechazo. No se definía el costo de los ajustes ni el efecto de las anulaciones sobre el costo promedio → RN-11 y RN-12. El Stock Ledger de HU-04 no cubría todos los tipos de movimiento → se añadió un escenario con los seis tipos. |
| Andamiaje | Generación de la estructura OpenSpec, los roles de agentes y la gobernanza. | Consistencia de nombres y referencias. | Referencias a `DECISIONES.md` cuando el archivo es `DECISIONS.md`; la convención de specs del orquestador (`hu-*.md`) contradecía la del analista (`<module>.md`) → se unificó en un archivo por módulo. |
