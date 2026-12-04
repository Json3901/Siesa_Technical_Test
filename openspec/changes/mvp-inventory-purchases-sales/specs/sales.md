# Especificación Funcional: Ventas

- **Change ID:** `mvp-inventory-purchases-sales`
- **Módulo:** `sales`
- **Autor:** Agente Analista

---

## HU-08: Registrar y Confirmar Venta
**Como** vendedor  
**Quiero** registrar una venta a un cliente seleccionando productos y cantidades  
**Para** despachar mercancía validando existencias en tiempo real y conservar los precios históricos de la operación.

### Reglas de negocio asociadas
- **RN-02, RN-03, RN-04, RN-06, RN-08, RN-09, RN-10.**

### Criterios de Aceptación (Given / When / Then)
1. **Confirmación de venta y congelación de precios/costos**
   - **Given** un cliente activo y un producto activo con `currentStock=10`, `salePrice=200.00` y `averageCost=120.00`
   - **When** registro una venta de `quantity=3`
   - **Then** en una transacción atómica:
     - Se crea la venta en estado `Confirmed` con `totalAmount=600.00`.
     - La línea guarda `unitPrice=200.00` y `unitCostSnapshot=120.00`.
     - `currentStock` baja a `7` y se inserta un movimiento `SaleOut` en el Stock Ledger con `balanceAfter=7`.
   - **And** si posteriormente se cambia `salePrice` del producto a `250.00`, al consultar esta venta sigue mostrando `unitPrice=200.00` y `totalAmount=600.00` (`RN-06`).
2. **Rechazo por stock insuficiente (y atomicidad multi-ítem)**
   - **Given** el producto A tiene `currentStock=10` y el producto B tiene `currentStock=2`
   - **When** intento registrar una venta con `A: 3` y `B: 5`
   - **Then** el sistema rechaza toda la venta con `409 Conflict` (`"Insufficient stock for product B..."`) y el stock de A permanece en `10` sin ningún movimiento creado (`RN-03`, `RN-04`).
3. **Control de concurrencia en ventas simultáneas**
   - **Given** un producto tiene `currentStock=1`
   - **When** dos solicitudes simultáneas intentan vender `quantity=1` del mismo producto
   - **Then** exactamente una venta se confirma (dejando `currentStock=0`) y la segunda es rechazada con `409 Conflict` (`RN-08`).
4. **Rechazo de producto repetido en varias líneas**
   - **Given** intento registrar una venta donde el mismo producto aparece en dos líneas
   - **When** envío la solicitud
   - **Then** el sistema responde `400 Bad Request` sin crear la venta (misma regla que en compras, HU-06).
5. **Rechazo de cliente o producto inactivo**
   - **Given** el cliente o alguno de los productos está inactivo
   - **When** intento registrar la venta
   - **Then** el sistema rechaza la operación con `422 Unprocessable Entity` (`RN-10`).

---

## HU-09: Anular Venta Confirmada
**Como** vendedor o supervisor  
**Quiero** anular una venta confirmada indicando un motivo  
**Para** devolver el stock al inventario con trazabilidad completa en el Stock Ledger.

### Reglas de negocio asociadas
- **RN-04, RN-05, RN-07, RN-11.**

### Criterios de Aceptación (Given / When / Then)
1. **Anulación exitosa de venta**
   - **Given** existe una venta confirmada de `quantity=3` del producto A y actualmente `currentStock=7`
   - **When** anulo la venta con `reason="Customer returned order"`
   - **Then** en una transacción atómica:
     - La venta pasa a estado `Cancelled` registrando `cancelledAt` y `cancellationReason`.
     - `currentStock` sube a `10`.
     - Se inserta un movimiento compensatorio `SaleCancelIn` de `quantity=3`, `unitCost` igual al `unitCostSnapshot` de la línea y `balanceAfter=10`.
     - El `averageCost` se recalcula como una entrada (`RN-05`) usando el `unitCostSnapshot`; si el costo no cambió desde la venta, el promedio queda igual.
2. **Doble anulación prohibida**
   - **Given** una venta ya está en estado `Cancelled`
   - **When** intento anularla nuevamente
   - **Then** el sistema responde `409 Conflict` sin alterar el inventario.

---

## HU-11: Consultar Ventas
**Como** vendedor o supervisor
**Quiero** listar las ventas registradas y ver el detalle de cada una
**Para** revisar lo vendido con sus precios históricos y, si corresponde, anular una venta desde su detalle.

### Reglas de negocio asociadas
- **RN-06:** El detalle muestra los precios y costos congelados al confirmar la venta, no los vigentes en el catálogo.
- **RN-07:** Las ventas anuladas siguen siendo visibles, con su estado `Cancelled`, fecha y motivo de anulación.

### Criterios de Aceptación (Given / When / Then)
1. **Listado de ventas**
   - **Given** existen ventas en estado `Confirmed` y `Cancelled`
   - **When** consulto el listado de ventas
   - **Then** el sistema las devuelve ordenadas de la más reciente a la más antigua con número/identificador, fecha, cliente, `totalAmount` y `status`.
2. **Filtros del listado**
   - **Given** existen ventas de varios clientes y estados
   - **When** filtro por cliente y/o por estado
   - **Then** el listado devuelve únicamente las ventas que cumplen todos los filtros aplicados.
3. **Detalle de una venta con precios históricos**
   - **Given** existe una venta confirmada con `unitPrice=200.00` y luego el `salePrice` del producto cambió a `250.00`
   - **When** consulto el detalle de la venta
   - **Then** cada línea muestra producto (SKU y nombre), `quantity`, `unitPrice=200.00` y subtotal, y la cabecera conserva su `totalAmount` original (`RN-06`).
4. **Venta inexistente**
   - **Given** no existe una venta con el identificador solicitado
   - **When** consulto su detalle
   - **Then** el sistema responde `404 Not Found`.
