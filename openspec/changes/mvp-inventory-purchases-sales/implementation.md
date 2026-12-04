# Bitácora de Implementación: MVP Sistema de Inventario, Compras y Ventas

- **Change ID:** `mvp-inventory-purchases-sales`
- **Complementa a:** `tasks.md`, que solo marca qué está hecho. Este archivo cuenta **qué se construyó en cada tarea**, dónde quedó y cómo se probó.
- **Rutas abreviadas:** `Api/`, `Application/`, `Domain/` e `Infrastructure/` equivalen a `src/backend/src/Siesa.Business.<Capa>/`. `tests/` equivale a `src/backend/tests/` y `web/` a `src/frontend/src/`.
- **Contratos HTTP y flujos de pantalla:** ver [`docs/endpoints-y-flujos.md`](../../../docs/endpoints-y-flujos.md).

---

## Incremento 0: scaffolding y piezas transversales

**Commits:** `ec55918` (núcleo backend), `9a71a69` (Docker y suites de pruebas) y `81068a7` (frontend).

| Tarea | Qué se hizo | Dónde |
| :--- | :--- | :--- |
| T-001 | Solución `.slnx` con 4 capas y 4 proyectos de pruebas. `Directory.Build.props` fija net10.0, nullable y warnings como errores. | `src/backend/Siesa.Business.slnx`, `Directory.Build.props` |
| T-002 | Paquetes: EF Core 10 + Npgsql + snake_case, FluentValidation, OpenAPI + Scalar, xUnit, NSubstitute, Testcontainers, NetArchTest y coverlet. | `*.csproj` |
| T-003 | Dispatcher propio (sin MediatR). `ICommand<T>` e `IQuery<T>`, handlers y pipeline. Registro automático de handlers y validadores por ensamblado. | `Application/Common/Dispatching/Dispatcher.cs`, `Abstractions/Messaging/` |
| T-004 | `ValidationBehavior` ejecuta FluentValidation y lanza `ValidationException`. `TransactionBehavior` aplica solo a commands: begin → handler → SaveChanges → commit, o rollback. | `Application/Common/Behaviors/` |
| T-005 | Excepciones de aplicación (validación, no encontrado, conflicto, regla de negocio). `Money` redondea AwayFromZero a 2 decimales (importes) y 4 (costos). | `Application/Common/Exceptions/`, `Money.cs` |
| T-006 | `IRepository<T>` e `IUnitOfWork` genéricos. `BusinessDbContext` con un schema por módulo (`catalog`, `inventory`, `purchasing`, `sales`). | `Infrastructure/Persistence/` |
| T-007 | `Program.cs` con `AppExceptionHandler`, que traduce excepciones a `ProblemDetails` 400/404/409/422 e incluye SQLSTATE 23505/23514. OpenAPI + Scalar y migración automática en Development. | `Api/Program.cs`, `Api/ErrorHandling/` |
| T-008 | `docker-compose.yml` con PostgreSQL 17. La API también corre en Docker (`Dockerfile`), porque Smart App Control bloquea los ejecutables .NET locales. | `docker-compose.yml`, `Dockerfile` |
| T-009 | Pruebas del dispatcher, behaviors, `Money` y excepciones. `PostgresFixture` (Testcontainers) y `ApiFactory` (`WebApplicationFactory`) como base compartida. | `tests/*/Common/`, `PostgresFixture.cs`, `ApiFactory.cs` |
| T-010 | NetArchTest valida la dirección de dependencias entre capas y que los módulos solo se usen entre sí vía `Contracts`. | `tests/Siesa.Business.ArchitectureTests/` |
| T-011 | **Pendiente.** `coverlet.runsettings` y `scripts/test-backend.ps1` existen en local pero están en `.gitignore`. | Ver README, "Qué quedó pendiente" |
| T-012 | Vite + React + TS. Layout de CoreUI Free portado a TSX, sin Redux. Proxy `/api` hacia el backend. | `src/frontend/`, `web/presentation/layout/` |
| T-013 | Capas `domain`, `application` (puertos y casos de uso), `infrastructure` (gateways HTTP) y `presentation`. Contenedor DI y `HttpClient` que parsea `ProblemDetails` a `ApiError`. | `web/di/`, `web/infrastructure/http/HttpClient.ts` |
| T-014 | Vitest + Testing Library + MSW con umbral de cobertura del 80 %. Helper `renderWithProviders`. | `web/test/`, `vite.config.ts` |

---

## Incremento 1: catálogo

### HU-01, productos (`182bfc6`)
- **T-101:** entidades `Product` y `ProductStock` con su migración `InitialCatalog`. Restricciones: SKU único, precio ≥ 0 y stock ≥ 0 (`CHECK`).
- **T-102:**
  - `CreateProductCommand` normaliza el SKU (trim y mayúsculas, RN-01) e inicializa el stock en 0 vía `IInventoryService`.
  - `UpdateProductCommand` no permite cambiar el SKU.
  - `SetProductStatusCommand` activa o desactiva el producto (RN-09).
- **T-103:** `GetProductsQuery` (búsqueda y estado) y `GetProductByIdQuery` sobre `ProductReadService`.
- **T-104:** endpoints `/api/products` (GET, GET por id, POST, PUT y PATCH status).
- **T-105:** `ProductHandlerTests`, `ProductValidatorTests`, `ProductPersistenceTests` (unique y checks reales en PostgreSQL) y `ProductEndpointTests` (201, 400, 404 y 409 por SKU duplicado).
- **T-106:** frontend completo (`ProductGateway`, `productUseCases`, `HttpProductGateway`, `ProductsPage` y `ProductFormModal`) con sus pruebas.

### HU-02, proveedores y clientes (`8c91d5d`)
- **T-111 y T-112:**
  - `BusinessPartner` es la base común de `Supplier` y `Customer`.
  - Handlers genéricos (`PartnerHandlers.cs`) y endpoints generados por `PartnerEndpoints.Map(...)` para ambas rutas.
- **T-113:** `PartnerHandlerTests`, `PartnerPersistenceTests` y `PartnerEndpointTests`.
- **T-114:** `PartnersPage` genérica, instanciada como `SuppliersPage` y `CustomersPage`, con su modal de formulario.
- **T-115:**
  - `ICatalogLookup` es el contrato que usan Compras, Ventas e Inventario para validar productos y terceros activos (RN-10).
  - `ModuleBoundaryTests` impide que otros módulos usen catálogo fuera de ese contrato.

---

## Incremento 2: compras, HU-06 (`c2cce56`)
- **T-201:**
  - Entidades `Purchase`, `PurchaseLine` y `StockMovement`.
  - `inventory.stock_movements` lleva `CHECK num_nonnulls(...) = 1`: cada movimiento tiene exactamente un documento origen.
  - Un trigger impide `UPDATE` y `DELETE` sobre el ledger (RN-07).
- **T-202:**
  - `IInventoryService.ReceiveAsync` recalcula el costo promedio ponderado (RN-05 y RN-11).
  - `ProductStockRepository.GetForUpdateAsync` bloquea los saldos con `SELECT … FOR UPDATE` ordenado por `product_id` (RN-08), lo que evita interbloqueos.
- **T-203:** `CreatePurchaseCommand` valida líneas, rechaza productos repetidos y valida terceros y productos activos.
- **T-204:** `POST /api/purchases`.
- **T-205:**
  - `CreatePurchaseTests` cubre el ejemplo del spec: 10×100 + 10×140 da un promedio de 120.
  - `StockLedgerPersistenceTests` prueba el trigger, los checks y el bloqueo.
  - `PurchaseEndpointTests` prueba la atomicidad multi-línea (RN-04).
- **T-206:** `NewPurchasePage` con `LinesEditor` (líneas dinámicas) y sus pruebas.
- **T-207:** `DemoDataSeeder` crea 6 productos, 2 proveedores, 2 clientes y una compra inicial a través del dispatcher, así que se respetan las mismas reglas.

## Incremento 3: ventas, HU-08 (`990b336`)
- **T-301:** entidades `Sale` y `SaleLine` con la migración `AddSales`. La línea guarda `UnitPrice` y `UnitCostSnapshot`.
- **T-302:** `IInventoryService.IssueAsync` descuenta stock sin tocar el costo promedio (RN-12) y rechaza el stock negativo con 409 (RN-03).
- **T-303:** `CreateSaleCommand` toma el precio del catálogo, nunca del cliente, y congela precio y costo (RN-06).
- **T-304:** `SaleEndpointTests` lanza dos ventas simultáneas de la última unidad contra PostgreSQL real; el resultado es exactamente un 201 y un 409.
- **T-305:** `SaleEndpoints`, `CreateSaleTests`, `SaleReadServiceTests` y `NewSalePage` (precio de catálogo no editable; ante un 409 refresca el stock).

## Incremento 4: consultas, HU-03, HU-04, HU-10 y HU-11 (`bd5094d`)
- **T-401:**
  - `InventoryReadService` y `GetInventoryQuery`: valorización = stock × costo promedio; stock bajo cuando stock ≤ mínimo.
  - `GetStockMovementsQuery` devuelve cada movimiento con tipo, número y id del documento origen.
  - `GetPurchasesQuery` y `GetSalesQuery` filtran por tercero y estado.
  - Se agregó `DocumentNumbers` (`PUR-`, `SAL-` y `ADJ-` + 6 dígitos).
- **T-402:**
  - Endpoints `GET /api/inventory`, `GET /api/products/{id}/stock-movements` y los listados de compras y ventas.
  - Pruebas en `InventoryEndpointTests`, `InventoryReadServiceTests` e `InventoryQueryTests`.
  - Se corrigió `ModuleBoundaryTests`, que no estaba revisando Purchasing ni Sales.
- **T-403:**
  - Pantallas: `InventoryPage` (filtros, total y alerta), `StockMovementsPage` (enlace al documento), `PurchasesPage`/`SalesPage` (`DocumentList`) y las páginas de detalle (`DocumentHeader`).
  - Rutas ocultas del menú y migas de pan con `matchPath`.

## Incremento 5: anulaciones, HU-07 y HU-09 (`e3135d3`)
- **T-501:**
  - `CancelPurchaseCommand` y `CancelSaleCommand` bloquean primero la fila del documento (`FOR UPDATE` en `DocumentRepositories.cs`) y luego los saldos.
  - Un documento ya anulado da 409.
  - La anulación de compra sale al costo original de la línea y da 409 si ya no hay stock para revertir.
  - La anulación de venta reingresa al `UnitCostSnapshot`.
  - En ambos casos se escribe un movimiento compensatorio y nunca se modifica el original (RN-07).
- **T-502:**
  - Pruebas: `CancelDocumentTests`, `DocumentRepositoryTests` y `CancellationEndpointTests` (doble anulación, stock insuficiente y dos anulaciones concurrentes: un 200 y un 409).
  - Frontend: `CancelDocumentButton`, un modal con motivo obligatorio, en las páginas de detalle.

## Incremento 6: ajustes, HU-05 (`bd33ec4`)
- **T-601:**
  - Entidad `InventoryAdjustment` con la migración `AddInventoryAdjustments`.
  - `CreateInventoryAdjustmentCommand`:
    - `In` exige `unitCost` y recalcula el promedio.
    - `Out` rechaza `unitCost` y sale al costo vigente.
    - El motivo es obligatorio (`ReasonRules`, compartida con las anulaciones).
  - `POST /api/inventory-adjustments`.
  - Pruebas: `InventoryAdjustmentTests` e `InventoryAdjustmentEndpointTests`.
  - Frontend: `AdjustmentModal` desde el botón *Adjust* del inventario.

## Cierre (`085b53c` y ajustes posteriores)
- **T-901:**
  - Tabla RN → prueba en `DECISIONS.md` §3.
  - Cobertura: Application e Infrastructure al 100 %, Api al 96.8 % y frontend al 97.8 %.
- **T-902:** README con pasos, estado actual y pendientes.
- **Ajuste de navegación:** *New purchase* y *New sale* salieron del menú lateral. Solo se crean desde el botón de su listado (*Purchases* y *Sales*).
