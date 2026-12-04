# Proposal: MVP Sistema de Inventario, Compras y Ventas

- **Change ID:** `mvp-inventory-purchases-sales`
- **Autor:** Agente PO
- **Estado:** `approved` *(Gate 1 aprobado por el humano el 2026-12-04)*

## 1. Problema / Necesidad de Negocio
Construir un sistema web usable desde el navegador que permita a una pequeña o mediana empresa gestionar su catálogo de productos, registrar compras a proveedores, registrar ventas a clientes y mantener un control exacto y auditable de su inventario mediante un **Stock Ledger** (libro de movimientos de inventario, equivalente al Kardex de la terminología contable) sin inconsistencias de stock ni pérdida de información histórica.

## 2. Alcance Incluido (MVP)
Se prioriza un alcance acotado, completo de punta a punta y con reglas de negocio sólidas:
1. **Catálogo maestro:**
   - Gestión de **Productos** (SKU único, nombre, precio de venta, estado activo/inactivo; el stock y el costo promedio son derivados y de solo lectura).
   - Gestión básica de **Proveedores** y **Clientes**.
2. **Inventario y Stock Ledger:**
   - Consulta de stock actual, costo promedio ponderado y valorización de inventario por producto.
   - Consulta de historial inmutable de movimientos (**Stock Ledger**) por producto.
   - Registro de **Ajustes manuales de inventario** (entrada/salida con motivo obligatorio, útil para inventario inicial o conteo físico).
   - Todo movimiento del Stock Ledger se clasifica con un tipo cerrado (`StockMovementType`, ver `RN-11`).
3. **Compras:**
   - Registro y confirmación de órdenes de compra a proveedores (incrementa stock, recalcula costo promedio ponderado y genera movimientos de entrada en el Stock Ledger).
   - Anulación de compras confirmadas mediante movimientos compensatorios (sin borrar registros).
   - Consulta de compras registradas (lista con filtros y detalle con sus líneas).
4. **Ventas:**
   - Registro y confirmación de ventas a clientes (valida stock disponible en transacción atómica, congela precio y costo histórico, descuenta stock y genera movimientos de salida en el Stock Ledger).
   - Anulación de ventas confirmadas mediante movimientos compensatorios que restauran el stock.
   - Consulta de ventas registradas (lista con filtros y detalle con sus líneas).

## 3. Fuera de Alcance Explícito (Non-Goals)
Alineado con las restricciones del enunciado y el presupuesto de tiempo (24h):
- Autenticación, usuarios, roles y permisos.
- Multiempresa (*multitenancy*) y múltiples bodegas/almacenes.
- Impuestos complejos (IVA diferenciado, retenciones), descuentos escalonados o facturación electrónica.
- Multimoneda y tasas de cambio.
- Mensajería asíncrona, eventos distribuidos o despliegue en la nube.
- Edición de compras o ventas ya confirmadas (en un ERP se anulan mediante compensación, no se mutan).

## 4. Invariantes / Reglas de Negocio Clave
- **RN-01 (Unicidad de SKU):** No pueden existir dos productos con el mismo SKU (comparación insensible a mayúsculas/minúsculas).
- **RN-02 (Integridad del stock — Solo mediante movimientos):** El stock de un producto jamás se edita directamente desde el catálogo; solo cambia a través de compras confirmadas, ventas confirmadas, anulaciones o ajustes manuales registrados en el Stock Ledger.
- **RN-03 (Prohibición de stock negativo):** Ninguna operación (venta, ajuste de salida o anulación de compra) puede dejar el stock de un producto menor a `0`.
- **RN-04 (Atomicidad transaccional):** Confirmar o anular una compra/venta debe actualizar la cabecera, los detalles, el stock/costo de todos los productos afectados y el Stock Ledger dentro de una única transacción atómica.
- **RN-05 (Costo Promedio Ponderado):** Al registrar cualquier entrada de inventario (`PurchaseIn`, `SaleCancelIn`, `AdjustmentIn`), el costo promedio del producto se recalcula como:
  `nuevo_costo = ((stock_actual * costo_actual) + (cantidad_entrada * costo_unitario_entrada)) / (stock_actual + cantidad_entrada)`, redondeado a 4 decimales.
- **RN-06 (Congelación de precios y costos históricos):** Cada línea de venta guarda el `unitPrice` aplicado y el `unitCostSnapshot` vigente al confirmarse; cambios futuros en el catálogo no alteran ventas pasadas.
- **RN-07 (Inmutabilidad y anulaciones compensatorias):** Los documentos confirmados y los movimientos del Stock Ledger nunca se eliminan físicamente. Una anulación cambia el estado a `Cancelled` y genera movimientos inversos trazables.
- **RN-08 (Control de concurrencia):** Si dos ventas simultáneas intentan consumir el último stock disponible de un mismo producto, solo una puede confirmarse y la otra debe rechazarse con error de conflicto/stock insuficiente.
- **RN-09 (Validación de cantidades y montos):** Las cantidades en líneas de compra, venta o ajuste deben ser estrictamente mayores a `0`; los precios y costos unitarios deben ser mayores o iguales a `0`.
- **RN-10 (Catálogo activo):** No se pueden crear compras, ventas ni ajustes utilizando productos, proveedores o clientes inactivos.
- **RN-11 (Tipos de movimiento del Stock Ledger):** Cada movimiento tiene un `movementType` perteneciente al enumerado cerrado `StockMovementType`; no se admiten valores libres:

  | `movementType` | Dirección | Origen (`referenceType`) | Costo unitario registrado (`unitCost`) | Efecto en `averageCost` |
  | :--- | :---: | :--- | :--- | :--- |
  | `PurchaseIn` | Entrada | `Purchase` | `unitCost` de la línea de compra | Se recalcula (`RN-05`) |
  | `PurchaseCancelOut` | Salida | `Purchase` | `unitCost` original de la línea anulada | No cambia (`RN-12`) |
  | `SaleOut` | Salida | `Sale` | `unitCostSnapshot` de la línea de venta | No cambia (`RN-12`) |
  | `SaleCancelIn` | Entrada | `Sale` | `unitCostSnapshot` original de la línea | Se recalcula (`RN-05`) |
  | `AdjustmentIn` | Entrada | `InventoryAdjustment` | `unitCost` informado (obligatorio, `>= 0`) | Se recalcula (`RN-05`) |
  | `AdjustmentOut` | Salida | `InventoryAdjustment` | `averageCost` vigente (no se informa) | No cambia (`RN-12`) |

  `quantity` se guarda siempre positiva; la dirección la determina el tipo. `balanceAfter` es el stock del producto inmediatamente después del movimiento.
- **RN-12 (Costo en salidas):** Las salidas (`SaleOut`, `AdjustmentOut`, `PurchaseCancelOut`) nunca modifican el `averageCost`. Si el stock llega a `0`, el `averageCost` conserva su último valor hasta la siguiente entrada.

## 5. Supuestos de Negocio
- El sistema opera con **una única bodega lógica** y **una única moneda** (valores numéricos con precisión decimal fija).
- Las cantidades de inventario son **enteros positivos** (unidades discretas); los precios y costos manejan 2 decimales (`NUMERIC(18,2)`), y el costo promedio hasta 4 decimales internos (`NUMERIC(18,4)`).
- Al crear una compra o venta desde la UI del MVP, se puede confirmar directamente en un solo flujo (con soporte en modelo para estados `Confirmed` y `Cancelled`, evitando fricción innecesaria de borradores salvo que se requiera).
- Al anular una compra, no se recalcula retroactivamente el costo promedio de ventas ya ocurridas; solo se revierte el stock si hay disponibilidad suficiente (`RN-03`).
- El sistema incluye **datos semilla** (productos, un proveedor y un cliente de ejemplo) para poder probarlo y demostrarlo desde el primer arranque. El stock inicial de la semilla se carga mediante movimientos del Stock Ledger, nunca editando el stock directamente (`RN-02`).

## 6. Priorización e Incrementos de Entrega
No se recorta el alcance: se **ordena por prioridad** en incrementos que siempre dejan un sistema demostrable. Cada incremento se cierra con código backend + frontend, pruebas automatizadas de sus reglas de negocio y commit antes de empezar el siguiente. Lo que no se alcance a implementar se declara en la sección "Qué quedó pendiente" del `README.md`.

| Prioridad | Incremento | HU | Resultado demostrable | RN cubiertas |
| :--- | :--- | :--- | :--- | :--- |
| **P1 — Núcleo** | 1. Catálogo | HU-01, HU-02 | Crear, editar y desactivar productos, proveedores y clientes | RN-01, RN-02, RN-09, RN-10 |
| | 2. Compras | HU-06 | Una compra sube el stock y recalcula el costo promedio | RN-04, RN-05, RN-09, RN-10, RN-11 |
| | 3. Ventas | HU-08 | Una venta valida stock, congela precios y resiste concurrencia | RN-03, RN-04, RN-06, RN-08, RN-11 |
| | 4. Consultas | HU-03, HU-04, HU-10, HU-11 | Panel de inventario, Stock Ledger por producto y lista/detalle de compras y ventas | RN-02, RN-07, RN-11 |
| **P2 — Compensaciones** | 5. Anulaciones | HU-09, HU-07 | Anular ventas y compras con movimientos compensatorios | RN-03, RN-04, RN-05, RN-07, RN-12 |
| **P3 — Complementario** | 6. Ajustes | HU-05 | Inventario inicial y correcciones por conteo físico | RN-03, RN-05, RN-11, RN-12 |

**Criterio de orden:** primero lo que habilita el flujo completo compra → stock → venta (sin catálogo no hay compras; sin compras no hay stock para vender). Las anulaciones dependen de documentos existentes y los ajustes son reemplazables en la demo por compras y datos semilla, por eso quedan al final.
