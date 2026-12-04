# Especificación Funcional: Catálogo (Productos, Proveedores y Clientes)

- **Change ID:** `mvp-inventory-purchases-sales`
- **Módulo:** `catalog`
- **Autor:** Agente Analista

---

## HU-01: Gestión de Productos
**Como** operador de inventario  
**Quiero** crear, listar, buscar, editar y desactivar productos del catálogo  
**Para** mantener disponibles los artículos que se compran y venden sin comprometer la integridad del stock.

### Reglas de negocio asociadas
- **RN-01:** El `SKU` debe ser único (insensible a mayúsculas/minúsculas y sin espacios sobrantes).
- **RN-02:** `currentStock` y `averageCost` inician en `0` y son de solo lectura en el catálogo.
- **RN-09:** `salePrice >= 0` y `minStockThreshold >= 0`.

### Criterios de Aceptación (Given / When / Then)
1. **Creación exitosa de producto**
   - **Given** no existe un producto con SKU `"LAP-001"`
   - **When** envío `sku="LAP-001"`, `name="Laptop Pro 14"`, `salePrice=1200.00`, `minStockThreshold=5`
   - **Then** el sistema crea el producto activo con `currentStock=0`, `averageCost=0` y retorna `201 Created`.
2. **Rechazo de SKU duplicado**
   - **Given** ya existe un producto con SKU `"LAP-001"`
   - **When** intento crear otro producto con SKU `"lap-001"`
   - **Then** el sistema rechaza la operación con `409 Conflict` y un mensaje claro en inglés (`"A product with SKU 'LAP-001' already exists."`).
3. **Edición segura sin alterar stock ni costo**
   - **Given** existe un producto con `currentStock=10` y `averageCost=800.00`
   - **When** actualizo `name`, `salePrice` o `minStockThreshold`
   - **Then** se actualizan solo los campos permitidos y `currentStock` / `averageCost` permanecen intactos.
4. **Desactivación lógica (soft deactivate)**
   - **Given** existe un producto activo que tiene movimientos históricos
   - **When** lo desactivo (`isActive=false`)
   - **Then** no se elimina físicamente, sigue visible en consultas históricas, pero no puede seleccionarse en nuevas compras ni ventas (`RN-10`).

---

## HU-02: Gestión de Proveedores y Clientes
**Como** operador comercial  
**Quiero** registrar, consultar, editar y desactivar proveedores y clientes  
**Para** asociar cada compra a un proveedor y cada venta a un cliente real.

### Reglas de negocio asociadas
- **RN-10:** Solo proveedores y clientes activos pueden usarse en nuevas transacciones.

### Criterios de Aceptación (Given / When / Then)
1. **Registro de proveedor / cliente**
   - **Given** ingreso `name` obligatorio y campos opcionales (`taxId`, `email`, `phone`)
   - **When** guardo el registro
   - **Then** se crea con `isActive=true` y retorna `201 Created`.
2. **Validación de nombre vacío**
   - **Given** envío `name=""` o solo espacios
   - **When** intento crear o actualizar un proveedor o cliente
   - **Then** el sistema responde `400 Bad Request` indicando el error de validación.
3. **Desactivación sin borrar historial**
   - **Given** un proveedor o cliente tiene compras o ventas asociadas
   - **When** lo desactivo
   - **Then** las compras/ventas previas conservan su referencia intacta y el registro deja de estar disponible para nuevas órdenes.
