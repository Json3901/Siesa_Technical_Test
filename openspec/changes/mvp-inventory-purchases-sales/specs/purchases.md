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
2. **Validación de líneas inválidas**
   - **Given** intento crear una compra sin ítems, o con alguna línea con `quantity <= 0` o `unitCost < 0`
   - **When** envío la solicitud
   - **Then** el sistema responde `400 Bad Request` indicando la línea y el campo inválido, sin crear la compra ni modificar inventario.
3. **Rechazo de producto repetido en varias líneas**
   - **Given** intento crear una compra donde el mismo producto aparece en dos líneas (p. ej. `A: 5 x 100.00` y `A: 3 x 120.00`)
   - **When** envío la solicitud
   - **Then** el sistema responde `400 Bad Request` (`"Product 'A' appears more than once in the purchase."`) sin crear la compra.
   - **Motivo:** el sistema no fusiona líneas automáticamente porque, si los costos unitarios difieren, tendría que decidir por su cuenta qué costo aplicar (o promediarlos), alterando el `averageCost` sin que el usuario lo vea. En el MVP cada producto aparece una sola vez por documento y el usuario ajusta cantidad o costo antes de enviar. La misma regla aplica a las ventas (HU-08).
4. **Rechazo de proveedor o producto inactivo**
   - **Given** el proveedor o alguno de los productos está inactivo (`isActive=false`)
   - **When** intento registrar la compra
   - **Then** el sistema rechaza toda la operación (`422 Unprocessable Entity`) sin modificar inventario (`RN-04`, `RN-10`).

---

## HU-07: Anular Compra Confirmada
**Como** encargado de compras  
**Quiero** anular una compra confirmada ingresando un motivo  
**Para** corregir errores de registro manteniendo el historial auditable sin eliminar documentos.

### Reglas de negocio asociadas
- **RN-03, RN-04, RN-07, RN-11, RN-12.**

### Criterios de Aceptación (Given / When / Then)
1. **Anulación exitosa con stock suficiente**
   - **Given** existe una compra confirmada de `quantity=10` del producto A y actualmente el producto A tiene `currentStock=15`
   - **When** anulo la compra con `reason="Wrong supplier"`
   - **Then** en una transacción atómica:
     - El estado de la compra cambia a `Cancelled` y guarda `cancelledAt` y `cancellationReason`.
     - `currentStock` del producto A baja a `5`.
     - Se inserta un movimiento compensatorio `PurchaseCancelOut` de `quantity=10`, `unitCost` igual al de la línea original y `balanceAfter=5`.
     - El `averageCost` del producto no cambia (`RN-12`).
2. **Bloqueo de anulación si ya se vendió parte del stock**
   - **Given** existe una compra confirmada de `quantity=10` del producto A, pero por ventas posteriores `currentStock=4`
   - **When** intento anular la compra
   - **Then** el sistema rechaza la anulación con `409 Conflict` (`"Cannot cancel purchase: insufficient stock to reverse product..."`) porque dejaría stock negativo (`RN-03`).
3. **Idempotencia / doble anulación prohibida**
   - **Given** una compra ya tiene estado `Cancelled`
   - **When** intento anularla nuevamente
   - **Then** el sistema responde `409 Conflict` sin alterar inventario.

---

## HU-10: Consultar Compras
**Como** encargado de compras
**Quiero** listar las compras registradas y ver el detalle de cada una
**Para** revisar lo que ingresó al inventario y, si corresponde, anular una compra desde su detalle.

### Reglas de negocio asociadas
- **RN-07:** Las compras anuladas siguen siendo visibles, con su estado `Cancelled`, fecha y motivo de anulación.

### Criterios de Aceptación (Given / When / Then)
1. **Listado de compras**
   - **Given** existen compras en estado `Confirmed` y `Cancelled`
   - **When** consulto el listado de compras
   - **Then** el sistema las devuelve ordenadas de la más reciente a la más antigua con número/identificador, fecha, proveedor, `totalAmount` y `status`.
2. **Filtros del listado**
   - **Given** existen compras de varios proveedores y estados
   - **When** filtro por proveedor y/o por estado
   - **Then** el listado devuelve únicamente las compras que cumplen todos los filtros aplicados.
3. **Detalle de una compra**
   - **Given** existe una compra con dos líneas
   - **When** consulto su detalle
   - **Then** el sistema muestra la cabecera (proveedor, fecha, estado, `totalAmount` y, si aplica, `cancelledAt` y `cancellationReason`) y cada línea con producto (SKU y nombre), `quantity`, `unitCost` y subtotal.
4. **Compra inexistente**
   - **Given** no existe una compra con el identificador solicitado
   - **When** consulto su detalle
   - **Then** el sistema responde `404 Not Found`.
