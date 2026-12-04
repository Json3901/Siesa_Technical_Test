# Especificación Funcional: Inventario y Stock Ledger

- **Change ID:** `mvp-inventory-purchases-sales`
- **Módulo:** `inventory`
- **Autor:** Agente Analista

---

## HU-03: Panel de Estado y Valorización de Inventario
**Como** responsable de inventario  
**Quiero** visualizar el stock actual, costo promedio, valor total en inventario y alertas de stock bajo de cada producto  
**Para** tomar decisiones oportunas de reposición y conocer el valor del inventario en tiempo real.

### Reglas de negocio asociadas
- **RN-02:** El stock mostrado coincide exactamente con el último saldo del Stock Ledger del producto.

### Criterios de Aceptación (Given / When / Then)
1. **Cálculo de valorización e indicador de stock bajo**
   - **Given** un producto tiene `currentStock=3`, `averageCost=50.00` y `minStockThreshold=5`
   - **When** consulto el resumen de inventario
   - **Then** el sistema muestra `inventoryValue=150.00` y marca el producto con indicador `lowStock=true`.
2. **Filtro de búsqueda y stock bajo**
   - **Given** existen múltiples productos en inventario
   - **When** filtro por texto (SKU/nombre) o por solo productos con stock bajo
   - **Then** la tabla devuelve únicamente los productos que cumplen el criterio.

---

## HU-04: Consulta de Stock Ledger por Producto
**Como** auditor o responsable de inventario  
**Quiero** consultar el historial cronológico completo de movimientos de un producto  
**Para** rastrear el origen exacto de cada entrada y salida de stock.

### Reglas de negocio asociadas
- **RN-07:** Los movimientos del Stock Ledger son inmutables (solo inserción).
- **RN-11:** Cada movimiento pertenece al enumerado cerrado `StockMovementType` (`PurchaseIn`, `PurchaseCancelOut`, `SaleOut`, `SaleCancelIn`, `AdjustmentIn`, `AdjustmentOut`).

### Criterios de Aceptación (Given / When / Then)
1. **Trazabilidad completa en el Stock Ledger**
   - **Given** un producto tuvo una compra (+10), una venta (-3) y una anulación de venta (+3)
   - **When** consulto el Stock Ledger de ese producto
   - **Then** se listan los 3 movimientos ordenados cronológicamente con `movementType` (`PurchaseIn`, `SaleOut`, `SaleCancelIn`), `quantity`, `unitCost`, `balanceAfter` (`10`, `7`, `10`), `referenceType`, `referenceId` y `createdAt`.
2. **Cobertura de todos los tipos de movimiento**
   - **Given** un producto tuvo un ajuste de entrada (+20), una compra (+10), la anulación de esa compra (-10), una venta (-5) y un ajuste de salida (-2)
   - **When** consulto su Stock Ledger
   - **Then** se listan en orden cronológico `AdjustmentIn`, `PurchaseIn`, `PurchaseCancelOut`, `SaleOut`, `AdjustmentOut` con `balanceAfter` `20`, `30`, `20`, `15`, `13`, y el último `balanceAfter` coincide con `currentStock` (`RN-02`).

---

## HU-05: Ajuste Manual de Inventario
**Como** responsable de inventario  
**Quiero** registrar un ajuste manual de entrada o salida con un motivo obligatorio  
**Para** cargar inventario inicial o corregir diferencias detectadas en conteo físico.

### Reglas de negocio asociadas
- **RN-02, RN-03, RN-04, RN-05, RN-09, RN-10, RN-11, RN-12.**
- `AdjustmentIn` exige `unitCost >= 0` y recalcula el costo promedio ponderado (`RN-05`).
- `AdjustmentOut` no recibe `unitCost`: se registra con el `averageCost` vigente y no altera el costo promedio (`RN-12`).

### Criterios de Aceptación (Given / When / Then)
1. **Ajuste de entrada exitoso (inventario inicial)**
   - **Given** un producto activo tiene `currentStock=0` y `averageCost=0`
   - **When** registro un ajuste `AdjustmentIn` de `quantity=20`, `unitCost=40.00` y `reason="Initial stock count"`
   - **Then** en una transacción atómica `currentStock` pasa a `20`, `averageCost` a `40.00` y se registra el movimiento en el Stock Ledger.
2. **Ajuste de salida válido**
   - **Given** un producto activo tiene `currentStock=10` y `averageCost=40.00`
   - **When** registro un ajuste `AdjustmentOut` de `quantity=2` y `reason="Damaged units"`
   - **Then** `currentStock` pasa a `8`, `averageCost` permanece en `40.00` y se registra el movimiento `AdjustmentOut` en el Stock Ledger con `unitCost=40.00` y `balanceAfter=8`.
3. **Rechazo de ajuste de salida que genera stock negativo**
   - **Given** un producto tiene `currentStock=2`
   - **When** intento registrar un ajuste `AdjustmentOut` de `quantity=5`
   - **Then** el sistema rechaza la operación con `409 Conflict` (`"Insufficient stock for product ..."`, `RN-03`), el stock permanece en `2` y no se crea ningún movimiento.
4. **Ajuste de entrada con costo promedio previo**
   - **Given** un producto activo tiene `currentStock=8` y `averageCost=40.00`
   - **When** registro un `AdjustmentIn` de `quantity=2`, `unitCost=50.00` y `reason="Found in physical count"`
   - **Then** `currentStock` pasa a `10` y `averageCost` a `42.00` (`(8*40 + 2*50) / 10`).
5. **Rechazo sin motivo**
   - **Given** envío `reason=""`
   - **When** intento registrar cualquier ajuste manual
   - **Then** el sistema responde `400 Bad Request`.
