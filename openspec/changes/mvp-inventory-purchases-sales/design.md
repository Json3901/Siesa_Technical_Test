# Design: MVP Sistema de Inventario, Compras y Ventas

- **Change ID:** `mvp-inventory-purchases-sales`
- **Autor:** Agente Arquitecto
- **Estado:** `approved` *(v2 — Gate 2 aprobado por el humano el 2026-12-04)*
- **Entradas:** `proposal.md` (aprobado en Gate 1), `specs/*.md` (HU-01 a HU-11, RN-01 a RN-12) y las decisiones de arquitectura del humano registradas en `DECISIONS.md` §4.

---

## 1. Esquema de Datos (PostgreSQL)

### 1.1 Convenciones
- **Un schema de PostgreSQL por módulo:** `catalog`, `inventory`, `purchasing`, `sales`. Un solo `DbContext` los cubre a todos para que una operación que cruza módulos (p. ej. una venta descuenta inventario) sea **una sola transacción** (RN-04).
- Tablas y columnas en inglés, `snake_case`, tablas en plural.
- Claves primarias `bigint GENERATED ALWAYS AS IDENTITY`. El número visible de documento se deriva del id (`PUR-000001`, `SAL-000001`, `ADJ-000001`).
- Fechas `timestamptz` en UTC. Cantidades `integer`. Precios y montos `NUMERIC(18,2)`. Costos promedio y de movimiento `NUMERIC(18,4)`.
- Enumerados como `text` + `CHECK` (legibles y cerrados, RN-11).
- **Doble barrera:** la capa de Aplicación valida cada regla; la base de datos la garantiza con constraints como última defensa.

### 1.2 Tablas por módulo

| Schema.Tabla | Columnas principales | Constraints relevantes |
| :--- | :--- | :--- |
| `catalog.products` | `id`, `sku`, `name`, `sale_price`, `min_stock_threshold`, `is_active`, `created_at`, `updated_at` | `UNIQUE(sku)` sobre el SKU normalizado (trim + mayúsculas) → RN-01. `CHECK(sale_price >= 0)`, `CHECK(min_stock_threshold >= 0)` → RN-09 |
| `catalog.suppliers` | `id`, `name`, `tax_id`, `email`, `phone`, `is_active`, `created_at`, `updated_at` | `CHECK(btrim(name) <> '')` |
| `catalog.customers` | igual que `suppliers` | igual que `suppliers` |
| `inventory.product_stocks` | `product_id` (PK y FK 1:1), `current_stock`, `average_cost`, `updated_at` | `CHECK(current_stock >= 0)` → RN-03. `CHECK(average_cost >= 0)`. Se crea en la misma transacción que el producto, con saldo `0` |
| `inventory.stock_movements` | `id`, `product_id`, `movement_type`, `quantity`, `unit_cost`, `balance_after`, `average_cost_after`, `purchase_id`, `sale_id`, `inventory_adjustment_id`, `created_at` | `CHECK(movement_type IN (6 tipos))` → RN-11. `CHECK(quantity > 0)`, `CHECK(balance_after >= 0)`. **`CHECK(num_nonnulls(purchase_id, sale_id, inventory_adjustment_id) = 1)`** con FK reales. Índice `(product_id, id)`. Trigger que rechaza `UPDATE`/`DELETE` → RN-07 |
| `inventory.inventory_adjustments` | `id`, `product_id`, `adjustment_type`, `quantity`, `unit_cost`, `reason`, `created_at` | `CHECK(adjustment_type IN ('In','Out'))`, `CHECK(quantity > 0)`, `CHECK(btrim(reason) <> '')` |
| `purchasing.purchases` | `id`, `supplier_id`, `status`, `total_amount`, `created_at`, `cancelled_at`, `cancellation_reason` | `CHECK(status IN ('Confirmed','Cancelled'))`, `CHECK((status = 'Cancelled') = (cancelled_at IS NOT NULL))` |
| `purchasing.purchase_lines` | `id`, `purchase_id`, `product_id`, `quantity`, `unit_cost`, `line_total` | `CHECK(quantity > 0)`, `CHECK(unit_cost >= 0)`. **`UNIQUE(purchase_id, product_id)`** (HU-06.3) |
| `sales.sales` | `id`, `customer_id`, `status`, `total_amount`, `created_at`, `cancelled_at`, `cancellation_reason` | igual que `purchases` |
| `sales.sale_lines` | `id`, `sale_id`, `product_id`, `quantity`, `unit_price`, `unit_cost_snapshot`, `line_total` | `CHECK(quantity > 0)`, `CHECK(unit_price >= 0)`. **`UNIQUE(sale_id, product_id)`**. Valores congelados → RN-06 |

**Por qué el stock vive en `inventory.product_stocks` y no en `catalog.products`:** cada módulo es dueño de sus datos. El catálogo describe *qué* se vende; Inventario es el único que conoce *cuánto hay y a qué costo*. Además, el bloqueo `FOR UPDATE` de RN-08 recae sobre `product_stocks`, sin bloquear ediciones del catálogo.

**Referencias entre schemas:** se mantienen FK reales entre módulos (p. ej. `sales.sale_lines.product_id → catalog.products.id`). Están en la misma base y garantizan integridad; si un módulo se extrajera en el futuro, esas FK se reemplazarían por validación vía contrato.

**Orden del Stock Ledger:** por `id`, no por `created_at` (que se repite dentro de una transacción).

### 1.3 Diagrama ER

```mermaid
erDiagram
    SUPPLIERS ||--o{ PURCHASES : "supplies"
    CUSTOMERS ||--o{ SALES : "buys"
    PURCHASES ||--|{ PURCHASE_LINES : "contains"
    SALES ||--|{ SALE_LINES : "contains"
    PRODUCTS ||--|| PRODUCT_STOCKS : "has balance"
    PRODUCTS ||--o{ PURCHASE_LINES : "is purchased in"
    PRODUCTS ||--o{ SALE_LINES : "is sold in"
    PRODUCTS ||--o{ INVENTORY_ADJUSTMENTS : "is adjusted by"
    PRODUCTS ||--o{ STOCK_MOVEMENTS : "has"
    PURCHASES ||--o{ STOCK_MOVEMENTS : "originates"
    SALES ||--o{ STOCK_MOVEMENTS : "originates"
    INVENTORY_ADJUSTMENTS ||--|| STOCK_MOVEMENTS : "originates"

    PRODUCTS {
        bigint id PK
        text sku UK "catalog, normalized, RN-01"
        text name
        numeric sale_price "18,2"
        int min_stock_threshold
        bool is_active "RN-10"
    }
    SUPPLIERS {
        bigint id PK
        text name "catalog"
        text tax_id
        text email
        text phone
        bool is_active
    }
    CUSTOMERS {
        bigint id PK
        text name "catalog"
        text tax_id
        text email
        text phone
        bool is_active
    }
    PRODUCT_STOCKS {
        bigint product_id PK, FK "inventory"
        int current_stock "CHECK >= 0, RN-03"
        numeric average_cost "18,4, RN-05"
    }
    STOCK_MOVEMENTS {
        bigint id PK
        bigint product_id FK "inventory"
        text movement_type "StockMovementType, RN-11"
        int quantity "CHECK > 0"
        numeric unit_cost "18,4"
        int balance_after "CHECK >= 0"
        numeric average_cost_after "18,4"
        bigint purchase_id FK "exactly one of the 3"
        bigint sale_id FK
        bigint inventory_adjustment_id FK
        timestamptz created_at
    }
    INVENTORY_ADJUSTMENTS {
        bigint id PK
        bigint product_id FK "inventory"
        text adjustment_type "In | Out"
        int quantity "CHECK > 0"
        numeric unit_cost "18,4"
        text reason
    }
    PURCHASES {
        bigint id PK
        bigint supplier_id FK "purchasing"
        text status "Confirmed | Cancelled"
        numeric total_amount "18,2"
        timestamptz cancelled_at
        text cancellation_reason
    }
    PURCHASE_LINES {
        bigint id PK
        bigint purchase_id FK "purchasing"
        bigint product_id FK "UNIQUE with purchase_id"
        int quantity "CHECK > 0"
        numeric unit_cost "18,2"
        numeric line_total "18,2"
    }
    SALES {
        bigint id PK
        bigint customer_id FK "sales"
        text status "Confirmed | Cancelled"
        numeric total_amount "18,2"
        timestamptz cancelled_at
        text cancellation_reason
    }
    SALE_LINES {
        bigint id PK
        bigint sale_id FK "sales"
        bigint product_id FK "UNIQUE with sale_id"
        int quantity "CHECK > 0"
        numeric unit_price "18,2 frozen, RN-06"
        numeric unit_cost_snapshot "18,4 frozen, RN-06"
        numeric line_total "18,2"
    }
```

---

## 2. Arquitectura y Estructura de Carpetas

### 2.1 Backend — Monolito Modular con Clean Architecture (N capas)
**Un proyecto por capa** y **módulos como carpetas/namespaces dentro de cada capa** (`Catalog`, `Inventory`, `Purchasing`, `Sales`). Los proyectos se nombran **solo por capa** (`Siesa.Business.<Capa>`); **ningún módulo tiene proyecto propio**. Los módulos viven como carpetas del CQRS en `Application/Modules/<Módulo>` (commands, queries, handlers, validadores, DTOs y servicios), y Domain e Infrastructure los reflejan con carpetas del mismo nombre. Los límites entre capas y entre módulos se hacen cumplir con **pruebas de arquitectura** (NetArchTest).

**Responsabilidad de cada capa:**

| Capa | Contiene | No contiene |
| :--- | :--- | :--- |
| **Domain** | Entidades, enums (`StockMovementType`, `DocumentStatus`, `AdjustmentType`), clase base `Entity` y elementos propios del negocio sin lógica de reglas | Reglas de negocio, validaciones, dependencias externas |
| **Application** | **Todas las reglas de negocio**, commands, queries y sus handlers, validadores, DTOs, servicios de aplicación, contratos entre módulos, interfaces de persistencia (`IRepository<T>`, `IUnitOfWork`, repositorios y read services específicos), el **dispatcher propio** y sus behaviors, excepciones de aplicación | EF Core, SQL, HTTP |
| **Infrastructure** | **Solo acceso a la base de datos:** `DbContext`, configuraciones EF, migraciones, `Repository<T>`, `UnitOfWork`, repositorios específicos (bloqueos `FOR UPDATE`) y read services (proyecciones de lectura) | Reglas de negocio |
| **Api (Presentación)** | Minimal APIs por módulo (traducen HTTP ↔ command/query y llaman al dispatcher), mapeo de excepciones a `ProblemDetails`, composición (DI), arranque (migraciones y semilla de demo) | Reglas de negocio, acceso directo a `DbContext` |

**Dependencias permitidas:** `Api → Application, Infrastructure` · `Infrastructure → Application, Domain` · `Application → Domain` · `Domain → (nada)`.
**Entre módulos:** un módulo solo usa a otro a través de su carpeta `Contracts` en Application (p. ej. Sales usa `Inventory.Contracts.IInventoryService`). La comunicación es **síncrona y en proceso, dentro del mismo Unit of Work** (sin eventos ni mensajería, que están fuera de alcance).

```text
src/backend/
├── Siesa.Business.slnx
├── src/
│   ├── Siesa.Business.Domain/
│   │   ├── Common/                      # Entity (base), IAuditable
│   │   ├── Catalog/                     # Product, Supplier, Customer
│   │   ├── Inventory/                   # ProductStock, StockMovement, InventoryAdjustment, StockMovementType, AdjustmentType
│   │   ├── Purchasing/                  # Purchase, PurchaseLine
│   │   └── Sales/                       # Sale, SaleLine (+ DocumentStatus en Common)
│   ├── Siesa.Business.Application/
│   │   ├── Abstractions/
│   │   │   ├── Messaging/               # ICommand<T>, IQuery<T>, ICommandHandler, IQueryHandler, IDispatcher, IPipelineBehavior
│   │   │   └── Persistence/             # IRepository<T>, IUnitOfWork
│   │   ├── Common/
│   │   │   ├── Dispatching/             # Dispatcher (resuelve handlers y behaviors desde DI)
│   │   │   ├── Behaviors/               # ValidationBehavior (todos), TransactionBehavior (solo commands)
│   │   │   ├── Exceptions/              # ValidationException, NotFoundException, ConflictException, BusinessRuleException
│   │   │   └── Money.cs                 # Redondeo (AwayFromZero, 2 y 4 decimales)
│   │   ├── Modules/
│   │   │   ├── Catalog/
│   │   │   │   ├── Contracts/           # ICatalogLookup (consultar productos/terceros activos desde otros módulos)
│   │   │   │   ├── Products/            # Commands/CreateProduct/{Command, Handler, Validator}, Queries/..., Dtos/, IProductRepository
│   │   │   │   ├── Suppliers/
│   │   │   │   └── Customers/
│   │   │   ├── Inventory/
│   │   │   │   ├── Contracts/           # IInventoryService: InitializeStock, Receive, Issue (RN-02, 03, 05, 11, 12)
│   │   │   │   ├── Services/            # InventoryService, WeightedAverageCostCalculator
│   │   │   │   ├── Adjustments/         # Commands + validators (HU-05)
│   │   │   │   └── Queries/             # InventorySummary (HU-03), StockLedger (HU-04), IInventoryReadService
│   │   │   ├── Purchasing/              # CreatePurchase, CancelPurchase, GetPurchases, GetPurchaseById
│   │   │   └── Sales/                   # CreateSale, CancelSale, GetSales, GetSaleById
│   │   └── DependencyInjection.cs
│   ├── Siesa.Business.Infrastructure/
│   │   ├── Persistence/
│   │   │   ├── BusinessDbContext.cs
│   │   │   ├── Configurations/{Catalog,Inventory,Purchasing,Sales}/   # IEntityTypeConfiguration por entidad, con su schema
│   │   │   ├── Migrations/              # Incluye trigger de inmutabilidad (SQL)
│   │   │   ├── Repository.cs            # Repository<T> genérico
│   │   │   ├── UnitOfWork.cs            # SaveChanges + Begin/Commit/Rollback de transacción
│   │   │   ├── Repositories/            # Específicos, p. ej. ProductStockRepository.GetForUpdateAsync (FOR UPDATE)
│   │   │   └── ReadServices/            # Proyecciones a DTO para las queries
│   │   └── DependencyInjection.cs
│   └── Siesa.Business.Api/
│       ├── Program.cs
│       ├── Endpoints/{Catalog,Inventory,Purchasing,Sales}/
│       ├── ErrorHandling/               # IExceptionHandler: excepciones de aplicación → ProblemDetails
│       └── Seeding/                     # DemoDataSeeder: crea la semilla enviando commands por el dispatcher
└── tests/
    ├── Siesa.Business.Application.UnitTests/      # xUnit + NSubstitute. 100 % de cobertura de Application
    ├── Siesa.Business.Infrastructure.Tests/       # xUnit + Testcontainers PostgreSQL. 100 % de Infrastructure (sin migraciones)
    ├── Siesa.Business.Api.IntegrationTests/       # WebApplicationFactory + Testcontainers. Al menos un test por endpoint; RN-04, RN-08
    └── Siesa.Business.ArchitectureTests/          # NetArchTest: dependencias entre capas y entre módulos
```

**Dispatcher propio (sin MediatR):** `IDispatcher.Send(command)` / `IDispatcher.Query(query)` resuelve el handler desde el contenedor de DI y lo envuelve con los behaviors registrados, en orden:
1. `ValidationBehavior` → ejecuta los validadores (FluentValidation) y lanza `ValidationException` (400).
2. `TransactionBehavior` (**solo commands**) → `BeginTransaction` → handler → `SaveChanges` → `Commit`; ante cualquier excepción, `Rollback`. **RN-04 se resuelve aquí, en un solo lugar.**

**Repositorio genérico + Unit of Work:**
- `IRepository<T>`: `GetByIdAsync`, `AddAsync`, `Update`, `ExistsAsync`. No expone `IQueryable` (Application no depende de EF).
- Repositorios específicos que extienden el genérico para lo que no es genérico: `IProductRepository.ExistsBySkuAsync`, `IProductStockRepository.GetForUpdateAsync(ids)` (bloqueo de RN-08), `IPurchaseRepository.GetForUpdateAsync(id)` (bloqueo al anular), etc.
- **Lado de lectura de CQRS:** las queries usan *read services* (`IInventoryReadService`, `IPurchaseReadService`, ...) implementados en Infrastructure con proyecciones directas a DTO, sin pasar por el repositorio genérico ni cargar entidades.
- `IUnitOfWork`: `SaveChangesAsync`, `BeginTransactionAsync`, `CommitAsync`, `RollbackAsync`. Solo el `TransactionBehavior` abre, confirma o revierte; los handlers pueden hacer `SaveChangesAsync` dentro de la transacción (restricción #3).

**Librerías:** EF Core 10 + `Npgsql.EntityFrameworkCore.PostgreSQL`, `EFCore.NamingConventions`, FluentValidation, `Microsoft.AspNetCore.OpenApi` + Scalar. Pruebas: xUnit, NSubstitute, Testcontainers.PostgreSql, `Microsoft.AspNetCore.Mvc.Testing`, NetArchTest.Rules, coverlet + ReportGenerator.

### 2.2 Frontend — React + TypeScript con Clean Architecture
Base: **CoreUI Free React Admin Template** (licencia MIT, Bootstrap 5, Vite). Se conserva su layout (sidebar, header, contenedor) y se eliminan las vistas de ejemplo. Se cita en `DECISIONS.md`.

| Capa | Contiene | Depende de |
| :--- | :--- | :--- |
| `domain` | Tipos de entidad, enums y reglas puras de UI (`isLowStock`, `lineTotal`, `documentNumber`) | nada |
| `application` | **Puertos** (interfaces `ProductRepository`, `PurchaseRepository`, ...) y **casos de uso** (`createPurchase`, `cancelSale`, ...) | `domain` |
| `infrastructure` | Cliente HTTP (fetch), implementaciones de los puertos, traducción de `ProblemDetails` a errores tipados | `application`, `domain` |
| `presentation` | Layout CoreUI, páginas por módulo, componentes, hooks (TanStack Query llamando a casos de uso) | `application`, `domain` |
| `di` | Composición: instancia las implementaciones y las provee por React Context | todas |

```text
src/frontend/src/
├── domain/{catalog,inventory,purchasing,sales}/
├── application/{ports,use-cases}/{catalog,inventory,purchasing,sales}/
├── infrastructure/{http,repositories}/
├── presentation/{layout,components,pages/{products,suppliers,customers,inventory,purchases,sales}}/
├── di/                    # AppContainer + DependenciesProvider
└── main.tsx
```

- Principio de inversión de dependencias: los componentes nunca llaman `fetch`; usan casos de uso que dependen de puertos.
- En desarrollo, Vite hace proxy de `/api` al backend (sin CORS).
- **Pruebas:** Vitest + React Testing Library + MSW. Los casos de uso se prueban con puertos falsos (sin React) y las páginas con MSW. Umbral de cobertura **80 %** configurado en Vitest (falla si no se cumple).

### 2.3 Ejecución local
- `docker-compose.yml` en la raíz con PostgreSQL 17 (Docker es opcional para ejecutar; **es necesario para las pruebas de Infraestructura e integración**, que usan Testcontainers).
- En el entorno Development, la API aplica migraciones y carga la semilla al arrancar.
- **Semilla:** productos, un proveedor y un cliente; el stock inicial entra por una **compra semilla** enviada como command por el dispatcher, así respeta todas las reglas y deja movimientos `PurchaseIn` en el ledger.

---

## 3. Contratos API

Prefijo `/api`. JSON en `camelCase`. Errores con **`ProblemDetails` (RFC 9457)**; las validaciones usan `ValidationProblemDetails` con detalle por campo y por línea (`lines[1].quantity`).

### 3.1 Endpoints

| Método | Ruta | HU | Éxito | Errores |
| :--- | :--- | :--- | :--- | :--- |
| GET | `/api/products?search=&isActive=` | HU-01 | 200 | |
| GET | `/api/products/{id}` | HU-01 | 200 | 404 |
| POST | `/api/products` | HU-01 | 201 + `Location` | 400, 409 (SKU duplicado) |
| PUT | `/api/products/{id}` | HU-01 | 200 | 400, 404, 409 |
| PATCH | `/api/products/{id}/status` `{ isActive }` | HU-01 | 204 | 404 |
| GET/POST/PUT/PATCH | `/api/suppliers…`, `/api/customers…` (misma forma) | HU-02 | 200/201/204 | 400, 404 |
| GET | `/api/inventory?search=&lowStockOnly=` | HU-03 | 200 | |
| GET | `/api/products/{id}/stock-movements` | HU-04 | 200 | 404 |
| POST | `/api/inventory-adjustments` | HU-05 | 201 | 400, 404, 409 (stock insuficiente), 422 (inactivo) |
| GET | `/api/purchases?supplierId=&status=` | HU-10 | 200 | |
| GET | `/api/purchases/{id}` | HU-10 | 200 | 404 |
| POST | `/api/purchases` | HU-06 | 201 + `Location` | 400, 404, 422 (inactivo) |
| POST | `/api/purchases/{id}/cancel` `{ reason }` | HU-07 | 200 | 400, 404, 409 (ya anulada / stock insuficiente) |
| GET | `/api/sales?customerId=&status=` | HU-11 | 200 | |
| GET | `/api/sales/{id}` | HU-11 | 200 | 404 |
| POST | `/api/sales` | HU-08 | 201 + `Location` | 400, 404, 409 (stock insuficiente), 422 (inactivo) |
| POST | `/api/sales/{id}/cancel` `{ reason }` | HU-09 | 200 | 400, 404, 409 (ya anulada) |

Sin paginación en el MVP; listados del más reciente al más antiguo.

### 3.2 Ejemplos de payload

```jsonc
// POST /api/purchases
{ "supplierId": 1, "lines": [ { "productId": 3, "quantity": 10, "unitCost": 140.00 } ] }

// POST /api/sales  (el precio NO se envía: se toma y congela del catálogo, RN-06)
{ "customerId": 1, "lines": [ { "productId": 3, "quantity": 3 } ] }

// POST /api/inventory-adjustments  (unitCost obligatorio solo para "In", RN-11)
{ "productId": 3, "type": "In", "quantity": 20, "unitCost": 40.00, "reason": "Initial stock count" }

// GET /api/products/3/stock-movements → 200
[ { "id": 15, "movementType": "PurchaseIn", "quantity": 10, "unitCost": 140.0000,
    "balanceAfter": 20, "averageCostAfter": 120.0000,
    "referenceType": "Purchase", "referenceId": 4, "referenceNumber": "PUR-000004",
    "createdAt": "2026-12-04T15:02:11Z" } ]

// 409 Conflict (ProblemDetails)
{ "type": "https://httpstatuses.io/409", "title": "Insufficient stock", "status": 409,
  "detail": "Insufficient stock for product 'LAP-001': available 2, requested 5." }
```

### 3.3 Mapeo de errores

| Excepción (capa Application) | HTTP | Ejemplos |
| :--- | :--- | :--- |
| `ValidationException` | 400 | Sin líneas, cantidad `<= 0`, producto repetido, motivo vacío |
| `NotFoundException` | 404 | Producto, proveedor, cliente o documento inexistente |
| `ConflictException` | 409 | SKU duplicado, stock insuficiente, documento ya anulado |
| `BusinessRuleException` | 422 | Producto, proveedor o cliente inactivo |
| `DbUpdateException` SQLSTATE `23505` (unique) | 409 | Carrera al crear un SKU duplicado |
| `DbUpdateException` SQLSTATE `23514` (check) | 409 | La BD frenó una violación no detectada por Application (se registra en log) |

---

## 4. Restricciones para el Implementador

1. **Capas:** el Dominio no contiene reglas; **toda regla de negocio vive en Application** (handlers, validadores y servicios). Infrastructure solo accede a la BD. Api solo traduce HTTP ↔ dispatcher. Las pruebas de arquitectura deben fallar si se viola.
2. **Módulos:** un módulo no referencia clases internas de otro; solo su carpeta `Contracts`. Prohibido acceder a tablas de otro módulo desde un repositorio o read service ajeno, salvo los read services de consulta explícitamente documentados (p. ej. el detalle de venta muestra SKU y nombre del producto).
3. **Transacciones (RN-04):** toda escritura pasa por un command; el `TransactionBehavior` es el único que abre, confirma (`Commit`) o revierte transacciones. Un handler **puede** llamar `IUnitOfWork.SaveChangesAsync` dentro de la transacción activa cuando necesita los ids generados por la base (p. ej. crear el producto y luego su `ProductStock`); nunca llama `Begin`, `Commit` ni `Rollback`. *(Ajuste durante HU-01, ver DECISIONS.md.)*
4. **Concurrencia (RN-08):** antes de leer stock, `IProductStockRepository.GetForUpdateAsync(ids)` ejecuta `SELECT ... FROM inventory.product_stocks WHERE product_id = ANY(@ids) ORDER BY product_id FOR UPDATE`. Aplica a ventas, compras y ajustes. Para anular, se bloquea primero el documento (`FOR UPDATE`) y luego los stocks.
5. **Stock (RN-02):** solo `IInventoryService` (Receive/Issue) modifica `product_stocks`, y siempre inserta el `StockMovement` correspondiente en la misma transacción.
6. **Inmutabilidad (RN-07):** sin endpoints ni métodos de repositorio para borrar o editar documentos confirmados o movimientos; una anulación solo cambia `status`, `cancelled_at` y `cancellation_reason`.
7. **Precios de venta (RN-06):** el cliente no envía `unitPrice`; el handler toma `sale_price` y `average_cost` vigentes y los congela en la línea.
8. **Redondeo:** `MidpointRounding.AwayFromZero`; costo promedio a 4 decimales, totales a 2.
9. **Pruebas por HU (obligatorio, en el mismo incremento):**
   - Unit tests xUnit con **100 % de cobertura en Application** (handlers, validadores, servicios, dispatcher y behaviors).
   - Tests de **Infrastructure al 100 %** contra PostgreSQL real (Testcontainers); se excluyen de la medición solo `Migrations/` y el `ModelSnapshot` (`[ExcludeFromCodeCoverage]`, justificado en `DECISIONS.md`).
   - **Al menos un test de integración por endpoint** creado.
   - Frontend con **80 % mínimo** de cobertura.
   - El CI falla si no se cumplen los umbrales.
10. **Idioma:** identificadores, mensajes, rutas y textos de UI en inglés.

---

## 5. Alternativas Consideradas y Trade-offs

| Decisión | Alternativa descartada | Por qué |
| :--- | :--- | :--- |
| Monolito modular: un proyecto por capa, módulos como carpetas + pruebas de arquitectura | Un proyecto por módulo y por capa (~19 proyectos) | Mantiene la separación por capas a nivel de compilación y la de módulos verificada por pruebas, sin horas de scaffolding. Un módulo puede extraerse a su propio proyecto más adelante sin cambiar su código. |
| Un solo `DbContext` con un schema por módulo | Un `DbContext` por módulo | Una venta toca Sales e Inventory: con un solo contexto la transacción es nativa (RN-04). Con varios contextos habría que compartir conexión y transacción manualmente. |
| Stock en `inventory.product_stocks` (1:1 con productos) | Stock dentro de `catalog.products` | Cada módulo es dueño de sus datos; el bloqueo de concurrencia no interfiere con la edición del catálogo. |
| Dominio con entidades y enums; reglas en Application | Dominio rico con reglas en las entidades | Decisión del humano: las reglas quedan junto a commands, queries y DTOs, en una sola capa fácil de probar con unit tests y mocks. |
| Dispatcher propio con behaviors de validación y transacción | MediatR | Sin dependencia con licencia comercial; el pipeline queda explícito y testeable. |
| Repositorio genérico + repositorios específicos + read services para queries | Exponer `IQueryable` desde el repositorio genérico | Application no depende de EF; las lecturas se proyectan directo a DTO sin cargar entidades. |
| Bloqueo pesimista `FOR UPDATE` ordenado | Concurrencia optimista (`xmin`) con reintentos | Resultado determinista (una pasa, la otra recibe 409), sin reintentos y sin interbloqueos. |
| Tres FK opcionales + `CHECK num_nonnulls = 1` en el ledger | `reference_type` + `reference_id` polimórfico | Integridad referencial real con el mismo esfuerzo. |
| Testcontainers para Infrastructure e integración | EF InMemory / SQLite | No soportan `FOR UPDATE`, transacciones ni constraints reales de PostgreSQL. |
| CoreUI Free React Admin Template (MIT, Bootstrap 5) | Apex Dashboard (pagado, Tailwind/shadcn, licencia prohíbe redistribuir en un repo público); layout propio con react-bootstrap | Cumple Bootstrap + aspecto de dashboard + licencia compatible con un repositorio público. |
| `bigint identity`, enumerados `text` + `CHECK`, migraciones y semilla automáticas en Development | UUID, `ENUM` nativos, pasos manuales | Ids legibles en la demo, migraciones simples, menos pasos en el README. |
