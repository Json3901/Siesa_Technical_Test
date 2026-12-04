# Reporte de Endpoints y Flujos Disponibles

**Estado al 2026-12-04:** las 11 HU del MVP están implementadas.

**Convenciones del API:**
- Base `http://localhost:5127` (API en Docker). El frontend (`http://localhost:5173`) llega por el proxy `/api` de Vite.
- JSON en `camelCase`.
- Los enums viajan como texto (`"In"`, `"Cancelled"`).
- Documentación interactiva en `/scalar/v1` (Development).

**Errores (`ProblemDetails`, RFC 9457):**

| Código | Cuándo |
| :--- | :--- |
| 400 | Validación, con detalle por campo (p. ej. `Lines[1].Quantity`). |
| 404 | No existe el producto, tercero o documento. |
| 409 | Conflicto: SKU duplicado, stock insuficiente o documento ya anulado. |
| 422 | Producto, proveedor o cliente inactivo. |

---

## 1. Endpoints

### 1.1 Sistema
| Método | Ruta | Respuesta |
| :--- | :--- | :--- |
| GET | `/api/health` | 200 `Healthy` (incluye el chequeo de la base de datos) |

### 1.2 Catálogo: productos (HU-01)
| Método | Ruta | Body | Éxito | Errores |
| :--- | :--- | :--- | :--- | :--- |
| GET | `/api/products?search=&isActive=` | | 200 `ProductDto[]` | |
| GET | `/api/products/{id}` | | 200 `ProductDto` | 404 |
| POST | `/api/products` | `{ sku, name, salePrice, minStockThreshold }` | 201 + `Location` | 400, 409 SKU duplicado |
| PUT | `/api/products/{id}` | `{ name, salePrice, minStockThreshold }` (el SKU no cambia) | 200 | 400, 404 |
| PATCH | `/api/products/{id}/status` | `{ isActive }` | 204 | 404 |

`ProductDto` tiene estos campos: `id`, `sku`, `name`, `salePrice`, `minStockThreshold`, `isActive`, `currentStock`, `averageCost`, `createdAt` y `updatedAt`.

### 1.3 Catálogo: proveedores y clientes (HU-02)
Las dos rutas tienen la misma forma: `/api/suppliers` y `/api/customers`.

| Método | Ruta | Body | Éxito | Errores |
| :--- | :--- | :--- | :--- | :--- |
| GET | `/api/suppliers?search=&isActive=` | | 200 `PartnerDto[]` | |
| GET | `/api/suppliers/{id}` | | 200 | 404 |
| POST | `/api/suppliers` | `{ name, taxId?, email?, phone? }` | 201 + `Location` | 400 |
| PUT | `/api/suppliers/{id}` | `{ name, taxId?, email?, phone? }` | 200 | 400, 404 |
| PATCH | `/api/suppliers/{id}/status` | `{ isActive }` | 204 | 404 |

### 1.4 Inventario (HU-03, HU-04, HU-05)
| Método | Ruta | Body | Éxito | Errores |
| :--- | :--- | :--- | :--- | :--- |
| GET | `/api/inventory?search=&lowStockOnly=` | | 200 `InventoryItemDto[]` | |
| GET | `/api/products/{id}/stock-movements` | | 200 `StockMovementDto[]` en orden cronológico | 404 |
| POST | `/api/inventory-adjustments` | `{ productId, type: "In"\|"Out", quantity, unitCost?, reason }` | 201 `InventoryAdjustmentDto`, con `Location` al ledger del producto | 400, 404, 409, 422 |

- **`InventoryItemDto`:** `productId`, `sku`, `name`, `isActive`, `currentStock`, `averageCost`, `inventoryValue` (stock × costo promedio), `minStockThreshold` y `lowStock` (verdadero si stock ≤ mínimo).
- **`StockMovementDto`:**
  - `movementType`: `PurchaseIn`, `PurchaseCancelOut`, `SaleOut`, `SaleCancelIn`, `AdjustmentIn` o `AdjustmentOut`.
  - `quantity`, `unitCost`, `balanceAfter` y `averageCostAfter`.
  - `referenceType` (`Purchase`, `Sale` o `InventoryAdjustment`), `referenceId`, `referenceNumber` (`PUR-000001`, `SAL-000001`, `ADJ-000001`) y `createdAt`.
- **Reglas del ajuste:**
  - `In` exige `unitCost` (≥ 0, 2 decimales) y recalcula el costo promedio.
  - `Out` no acepta `unitCost` (400) y sale al costo promedio vigente.
  - `reason` es obligatorio, máximo 500 caracteres.

### 1.5 Compras (HU-06, HU-07, HU-10)
| Método | Ruta | Body | Éxito | Errores |
| :--- | :--- | :--- | :--- | :--- |
| GET | `/api/purchases?supplierId=&status=Confirmed\|Cancelled` | | 200 `PurchaseSummaryDto[]`, del más reciente al más antiguo | 400 si el estado no es válido |
| GET | `/api/purchases/{id}` | | 200 `PurchaseDto` con líneas | 404 |
| POST | `/api/purchases` | `{ supplierId, lines: [{ productId, quantity, unitCost }] }` | 201 + `Location` | 400, 404, 422 |
| POST | `/api/purchases/{id}/cancel` | `{ reason }` | 200 `PurchaseDto` anulada | 400, 404, 409 ya anulada o stock insuficiente para revertir |

### 1.6 Ventas (HU-08, HU-09, HU-11)
| Método | Ruta | Body | Éxito | Errores |
| :--- | :--- | :--- | :--- | :--- |
| GET | `/api/sales?customerId=&status=Confirmed\|Cancelled` | | 200 `SaleSummaryDto[]`, del más reciente al más antiguo | 400 si el estado no es válido |
| GET | `/api/sales/{id}` | | 200 `SaleDto` con líneas | 404 |
| POST | `/api/sales` | `{ customerId, lines: [{ productId, quantity }] }` (el precio no se envía) | 201 + `Location` | 400, 404, 409 stock insuficiente, 422 |
| POST | `/api/sales/{id}/cancel` | `{ reason }` | 200 `SaleDto` anulada | 400, 404, 409 ya anulada |

Cada línea de `SaleDto` trae `unitPrice` y `unitCostSnapshot`. Los dos se congelan al momento de la venta (RN-06).

---

## 2. Flujos de negocio (qué pasa por dentro)

Todos los flujos que mueven stock se ejecutan en **una sola transacción de PostgreSQL** (`TransactionBehavior`). Si cualquier línea falla, no se guarda nada (RN-04).

### 2.1 Registrar compra (HU-06)
```
POST /api/purchases
 ├─ Validación (FluentValidation): al menos una línea, cantidad > 0, costo ≥ 0, sin productos repetidos → 400
 ├─ ICatalogLookup: proveedor y productos existen (404) y están activos (422)
 ├─ BEGIN
 │   ├─ Inserta la compra y sus líneas (estado Confirmed)
 │   ├─ SELECT … FROM product_stocks … ORDER BY product_id FOR UPDATE
 │   ├─ Por línea: nuevo promedio = (stock×promedio + cant×costo) / (stock + cant)
 │   └─ Escribe un PurchaseIn por línea en el Stock Ledger y actualiza el saldo
 └─ COMMIT → 201 con número PUR-000NNN
```

### 2.2 Registrar venta (HU-08)
```
POST /api/sales
 ├─ Validación → 400, catálogo → 404 / 422
 ├─ BEGIN
 │   ├─ Bloquea saldos FOR UPDATE ordenados por product_id
 │   ├─ Si alguna línea pide más que el stock → 409 y ROLLBACK de todo
 │   ├─ Congela unitPrice (del catálogo) y unitCostSnapshot (promedio actual)
 │   └─ Escribe un SaleOut por línea; el costo promedio NO cambia
 └─ COMMIT → 201 con número SAL-000NNN
```
Con dos ventas simultáneas de la última unidad, la segunda espera el bloqueo, ve stock 0 y recibe 409.

### 2.3 Anular compra (HU-07)
```
POST /api/purchases/{id}/cancel { reason }
 ├─ Motivo obligatorio (≤ 500) → 400
 ├─ BEGIN
 │   ├─ SELECT … FROM purchases WHERE id = … FOR UPDATE   (serializa anulaciones)
 │   ├─ Ya anulada → 409
 │   ├─ Bloquea saldos; si ya no hay stock para sacar lo comprado → 409
 │   ├─ Escribe PurchaseCancelOut al costo original de la línea
 │   └─ Marca la compra Cancelled con fecha y motivo (el movimiento original no se toca)
 └─ COMMIT → 200
```

### 2.4 Anular venta (HU-09)
Sigue el mismo patrón que la anulación de compra, con estas diferencias:
- Escribe un `SaleCancelIn`: devuelve las unidades al inventario al `unitCostSnapshot` de la venta.
- Esa entrada se promedia como cualquier otra.
- Con dos anulaciones simultáneas de la misma venta, el resultado es un 200 y un 409, y el stock se devuelve una sola vez.

### 2.5 Ajuste manual (HU-05)
```
POST /api/inventory-adjustments
 ├─ In  → requiere unitCost, escribe AdjustmentIn y recalcula el promedio
 └─ Out → sin unitCost, valida stock (409), escribe AdjustmentOut al promedio vigente
 → 201 con número ADJ-000NNN, saldo y promedio resultantes
```

### 2.6 Garantías transversales
- **Saldo y ledger:** el saldo de `product_stocks` siempre coincide con el `balanceAfter` del último movimiento (RN-02).
- **Ledger inmutable:** un trigger en la base de datos rechaza `UPDATE` y `DELETE`. Las correcciones se hacen con movimientos compensatorios (RN-07).
- **Sin stock negativo:** se valida en Application y además con un `CHECK` en la base de datos (RN-03).

---

## 3. Flujos de usuario en la interfaz

El menú lateral tiene *Dashboard*, *Products*, *Inventory*, *Suppliers*, *Customers*, *Purchases* y *Sales*. Las pantallas de creación y de detalle no aparecen en el menú: se abren desde su listado.

| Flujo | Recorrido |
| :--- | :--- |
| Ver estado del sistema | *Dashboard*: muestra la salud del API y de la base de datos. |
| Gestionar productos | *Products*: buscar y filtrar por estado, *New product*, *Edit*, *Activate/Deactivate*. |
| Gestionar terceros | *Suppliers* / *Customers*: mismo patrón de lista y modal. |
| Registrar compra | *Purchases* → **New purchase** → proveedor, líneas (producto, cantidad, costo) → *Confirm purchase*. Se muestra el número asignado con un enlace *View purchase*. |
| Registrar venta | *Sales* → **New sale** → cliente, líneas (el precio unitario sale del catálogo y no se edita) → *Confirm sale*. Se muestra el número con enlace al detalle. Si el stock no alcanza, se muestra el error 409 y se refresca el stock. |
| Consultar documentos | *Purchases* / *Sales*: lista con filtro por tercero y estado. Clic en el número abre el detalle (cabecera, líneas, totales y estado). |
| Anular documento | Detalle de un documento confirmado → *Cancel purchase/sale* → motivo → *Confirm cancellation*. El estado pasa a *Cancelled* y se muestra el motivo. |
| Ver inventario | *Inventory*: stock, costo promedio, valor y alerta *Low stock*. Tiene filtro *Low stock only* y total valorizado. |
| Ver Stock Ledger | *Inventory* → clic en el SKU. Muestra los movimientos con saldo y promedio después de cada uno, y enlace al documento origen. |
| Ajustar inventario | *Inventory* → *Adjust* (solo productos activos) → tipo, cantidad, costo (solo en entradas), motivo → *Record adjustment*. Se muestra el nuevo saldo. |

---

## 4. Ejemplo de recorrido completo con curl

Usa los datos semilla (proveedor 1, cliente 1 y producto 1).

```bash
API=http://localhost:5127
curl -s -X POST $API/api/purchases -H 'Content-Type: application/json' \
  -d '{"supplierId":1,"lines":[{"productId":1,"quantity":10,"unitCost":140}]}'
curl -s -X POST $API/api/sales -H 'Content-Type: application/json' \
  -d '{"customerId":1,"lines":[{"productId":1,"quantity":3}]}'
curl -s -X POST $API/api/sales/1/cancel -H 'Content-Type: application/json' \
  -d '{"reason":"Customer returned the goods"}'
curl -s -X POST $API/api/inventory-adjustments -H 'Content-Type: application/json' \
  -d '{"productId":1,"type":"Out","quantity":1,"reason":"Damaged unit"}'
curl -s $API/api/products/1/stock-movements
```
