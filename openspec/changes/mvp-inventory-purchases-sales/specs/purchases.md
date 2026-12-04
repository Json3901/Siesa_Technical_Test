# Especificación Funcional: Compras

- **Change ID:** `mvp-inventory-purchases-sales`
- **Módulo:** `purchases`
- **Autor:** Agente Analista

---

## HU-06: Registrar y Confirmar Compra
**Como** encargado de compras  
**Quiero** registrar una compra a un proveedor con uno o más productos, cantidades y costos unitarios  
**Para** ingresar mercancía al inventario y actualizar automáticamente el costo promedio ponderado.

### Reglas de negocio asociadas
- **RN-02, RN-04, RN-05, RN-09, RN-10.**

### Criterios de Aceptación (Given / When / Then)
1. **Confirmación de compra y cálculo de Costo Promedio Ponderado**
   - **Given** un proveedor activo y un producto activo con `currentStock=10` y `averageCost=100.00`
   - **When** registro una compra con `quantity=10` y `unitCost=140.00`
   - **Then** en una transacción atómica:
     - Se crea la compra con estado `Confirmed` y `totalAmount=1400.00`.
     - El producto queda con `currentStock=20` y `averageCost=120.00` (`(10*100 + 10*140) / 20`).
     - Se inserta un movimiento `PurchaseIn` en el Stock Ledger con `balanceAfter=20` y referencia a la compra.
2. **Validación de líneas inválidas o duplicadas**
   - **Given** intento crear una compra sin ítems, con `quantity <= 0`, `unitCost < 0` o con un producto repetido en dos líneas
   - **When** envío la solicitud
   - **Then** el sistema responde `400 Bad Request` detallando el error (si se consolidan o rechazan líneas duplicadas, se rechaza explícitamente en MVP para evitar ambigüedad de costos).
3. **Rechazo de proveedor o producto inactivo**
   - **Given** el proveedor o alguno de los productos está inactivo (`isActive=false`)
   - **When** intento registrar la compra
   - **Then** el sistema rechaza toda la operación (`422 Unprocessable Entity`) sin modificar inventario (`RN-04`, `RN-10`).

---

## HU-07: Anular Compra Confirmada
**Como** encargado de compras  
**Quiero** anular una compra confirmada ingresando un motivo  
**Para** corregir errores de registro manteniendo el historial auditable sin eliminar documentos.

### Reglas de negocio asociadas
- **RN-03, RN-04, RN-07.**

### Criterios de Aceptación (Given / When / Then)
1. **Anulación exitosa con stock suficiente**
   - **Given** existe una compra confirmada de `quantity=10` del producto A y actualmente el producto A tiene `currentStock=15`
   - **When** anulo la compra con `reason="Wrong supplier"`
   - **Then** en una transacción atómica:
     - El estado de la compra cambia a `Cancelled` y guarda `cancelledAt` y `cancellationReason`.
     - `currentStock` del producto A baja a `5`.
     - Se inserta un movimiento compensatorio `PurchaseCancelOut` de `quantity=10` y `balanceAfter=5`.
2. **Bloqueo de anulación si ya se vendió parte del stock**
   - **Given** existe una compra confirmada de `quantity=10` del producto A, pero por ventas posteriores `currentStock=4`
   - **When** intento anular la compra
   - **Then** el sistema rechaza la anulación con `409 Conflict` (`"Cannot cancel purchase: insufficient stock to reverse product..."`) porque dejaría stock negativo (`RN-03`).
3. **Idempotencia / doble anulación prohibida**
   - **Given** una compra ya tiene estado `Cancelled`
   - **When** intento anularla nuevamente
   - **Then** el sistema responde `409 Conflict` sin alterar inventario.
