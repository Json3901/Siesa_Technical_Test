# Tasks: MVP Sistema de Inventario, Compras y Ventas

- **Change ID:** `mvp-inventory-purchases-sales`
- **Autor:** Agente Desarrollador (Planner)
- **Base:** `design.md` v2 (aprobado en Gate 2) y `proposal.md` §6 (priorización).

## Leyenda de Enrutamiento de Modelos
- `[TIER: HIGH | Opus/Pro]` — Decisiones complejas, concurrencia, SQL crítico, piezas transversales.
- `[TIER: MEDIUM | Sonnet/Standard]` — Handlers, reglas de negocio, transacciones EF Core, flujos React con estado, diseño de tests.
- `[TIER: LOW | Haiku/Flash]` — DTOs, configuraciones EF mecánicas, endpoints de mapeo, componentes presentacionales, estilos.

## Definición de Hecho (por HU)
- Código backend + frontend de la HU.
- Unit tests: 100 % de cobertura de Application e Infrastructure del código nuevo.
- Al menos un test de integración por endpoint nuevo.
- Tests del frontend del código nuevo (umbral global ≥ 80 %).
- `dotnet build`, `dotnet test` y `npm run build` / `npm test` en verde.
- Commit con Conventional Commits.

---

## Incremento 0 — Scaffolding y piezas transversales

### Backend
- [x] **T-001** `[TIER: LOW | Haiku/Flash]` — Crear solución `src/backend/Siesa.Business.slnx` con proyectos `Domain`, `Application`, `Infrastructure`, `Api` y los 4 proyectos de tests; referencias entre proyectos según la regla de dependencias; `Directory.Build.props` (net10.0, nullable, warnings como errores).
- [x] **T-002** `[TIER: LOW | Haiku/Flash]` — Agregar paquetes NuGet (EF Core 10, Npgsql, EFCore.NamingConventions, FluentValidation, OpenApi + Scalar, xUnit, NSubstitute, Testcontainers.PostgreSql, Mvc.Testing, NetArchTest.Rules, coverlet).
- [x] **T-003** `[TIER: HIGH | Opus/Pro]` — Dispatcher propio: `ICommand<T>`, `IQuery<T>`, handlers, `IPipelineBehavior`, `Dispatcher` con resolución por DI y registro automático de handlers/validadores por ensamblado.
- [x] **T-004** `[TIER: HIGH | Opus/Pro]` — `ValidationBehavior` (FluentValidation → `ValidationException`) y `TransactionBehavior` (solo commands: Begin → handler → SaveChanges → Commit / Rollback).
- [x] **T-005** `[TIER: MEDIUM | Sonnet/Standard]` — Excepciones de aplicación (`ValidationException`, `NotFoundException`, `ConflictException`, `BusinessRuleException`) y utilitario `Money` (redondeo AwayFromZero a 2 y 4 decimales).
- [x] **T-006** `[TIER: MEDIUM | Sonnet/Standard]` — `IRepository<T>`, `IUnitOfWork`; implementación `Repository<T>`, `UnitOfWork` e `BusinessDbContext` (schemas por módulo, snake_case).
- [x] **T-007** `[TIER: MEDIUM | Sonnet/Standard]` — Api: `Program.cs`, `IExceptionHandler` → `ProblemDetails` (400/404/409/422 y SQLSTATE 23505/23514), OpenAPI + Scalar, migración automática en Development.
- [x] **T-008** `[TIER: LOW | Haiku/Flash]` — `docker-compose.yml` con PostgreSQL 17 y cadena de conexión en `appsettings.Development.json`.
- [x] **T-009 (QA)** `[TIER: MEDIUM | Sonnet/Standard]` — Unit tests del dispatcher, behaviors, `Money` y excepciones (100 %); tests de `UnitOfWork` con Testcontainers *(los de `Repository<T>` y la traducción de errores de PostgreSQL se completan en T-105, porque requieren una entidad)*; fixture compartido de PostgreSQL; `WebApplicationFactory` base para integración.
- [x] **T-010 (QA)** `[TIER: MEDIUM | Sonnet/Standard]` — Tests de arquitectura (NetArchTest): dependencias entre capas *(hecho)*; la regla de módulos solo vía `Contracts` se agrega cuando exista el primer contrato (T-115).
- [ ] **T-011** `[TIER: LOW | Haiku/Flash]` — Cobertura: `coverlet.runsettings` (excluye `Migrations/`), script de umbrales y actualización de `ci.yml`.

### Frontend
- [x] **T-012** `[TIER: LOW | Haiku/Flash]` — Proyecto Vite + React + TypeScript con el layout de CoreUI Free React Admin Template portado a TSX (sin Redux ni vistas de ejemplo), proxy `/api` en Vite.
- [x] **T-013** `[TIER: MEDIUM | Sonnet/Standard]` — Estructura Clean Architecture (`domain`, `application`, `infrastructure`, `presentation`, `di`), cliente HTTP tipado con parseo de `ProblemDetails`, `DependenciesProvider`, TanStack Query.
- [x] **T-014 (QA)** `[TIER: LOW | Haiku/Flash]` — Vitest + RTL + MSW con umbral de cobertura 80 %; tests del cliente HTTP.

---

## Incremento 1 (P1) — Catálogo

### HU-01: Gestión de Productos
- [x] **T-101** `[TIER: LOW | Haiku/Flash]` — Entidades `Product` y `ProductStock`; configuraciones EF (`catalog.products`, `inventory.product_stocks`) con constraints; migración.
- [x] **T-102** `[TIER: MEDIUM | Sonnet/Standard]` — Commands `CreateProduct` (normaliza SKU, RN-01; crea `ProductStock` en 0 vía `IInventoryService.InitializeStock`), `UpdateProduct`, `SetProductStatus` con validadores (RN-09).
- [x] **T-103** `[TIER: LOW | Haiku/Flash]` — Queries `GetProducts` (búsqueda, estado) y `GetProductById` con read service.
- [x] **T-104** `[TIER: LOW | Haiku/Flash]` — Endpoints `/api/products`.
- [x] **T-105 (QA)** `[TIER: MEDIUM | Sonnet/Standard]` — Unit tests (RN-01, RN-09), tests de infraestructura (unique, checks) y de integración por endpoint (201, 409 por SKU duplicado, 400, 404).
- [x] **T-106** `[TIER: MEDIUM | Sonnet/Standard]` — Frontend: puerto, caso de uso, repositorio HTTP, páginas de lista/crear/editar/activar + tests.

### HU-02: Gestión de Proveedores y Clientes
- [x] **T-111** `[TIER: LOW | Haiku/Flash]` — Entidades, configuraciones y migración de `catalog.suppliers` y `catalog.customers`.
- [x] **T-112** `[TIER: LOW | Haiku/Flash]` — Commands/queries/endpoints CRUD + desactivación (siguiendo el patrón de HU-01).
- [x] **T-113 (QA)** `[TIER: LOW | Haiku/Flash]` — Unit tests, tests de infraestructura e integración por endpoint.
- [x] **T-114** `[TIER: LOW | Haiku/Flash]` — Frontend: páginas de proveedores y clientes + tests.
- [x] **T-115** `[TIER: MEDIUM | Sonnet/Standard]` — `ICatalogLookup` (contrato para que otros módulos validen productos/terceros activos, RN-10) + tests.

---

## Incremento 2 (P1) — Compras · HU-06
- [x] **T-201** `[TIER: LOW | Haiku/Flash]` — Entidades `Purchase`, `PurchaseLine`, `StockMovement`; configuraciones (`purchasing.*`, `inventory.stock_movements` con `CHECK num_nonnulls`), trigger de inmutabilidad; migración.
- [x] **T-202** `[TIER: HIGH | Opus/Pro]` — `IInventoryService.Receive` + `WeightedAverageCostCalculator` (RN-05, RN-11) y `ProductStockRepository.GetForUpdateAsync` (`FOR UPDATE` ordenado, RN-08).
- [x] **T-203** `[TIER: MEDIUM | Sonnet/Standard]` — `CreatePurchase` (validaciones RN-09, duplicados, RN-10 vía `ICatalogLookup`).
- [x] **T-204** `[TIER: LOW | Haiku/Flash]` — Endpoint `POST /api/purchases`.
- [x] **T-205 (QA)** `[TIER: MEDIUM | Sonnet/Standard]` — Unit tests (RN-05 con el ejemplo 10×100 + 10×140 = 120), infraestructura (bloqueo, checks, trigger) e integración (RN-04: atomicidad multi-línea).
- [x] **T-206** `[TIER: MEDIUM | Sonnet/Standard]` — Frontend: formulario de compra con líneas dinámicas + tests.
- [x] **T-207** `[TIER: LOW | Haiku/Flash]` — Semilla de demo (productos, proveedor, cliente y compra semilla vía dispatcher).

## Incremento 3 (P1) — Ventas · HU-08
- [x] **T-301** `[TIER: LOW | Haiku/Flash]` — Entidades `Sale`, `SaleLine`; configuraciones `sales.*`; migración.
- [x] **T-302** `[TIER: MEDIUM | Sonnet/Standard]` — `IInventoryService.Issue` (RN-03, RN-12).
- [x] **T-303** `[TIER: MEDIUM | Sonnet/Standard]` — `CreateSale` (congela precio y costo, RN-06; stock insuficiente → 409).
- [ ] **T-304 (QA)** `[TIER: HIGH | Opus/Pro]` — Test de integración de concurrencia real (RN-08: dos ventas simultáneas del último stock) y de atomicidad multi-ítem.
- [x] **T-305** `[TIER: MEDIUM | Sonnet/Standard]` — Endpoint, unit tests, tests de infraestructura y frontend del formulario de venta.

## Incremento 4 (P1) — Consultas · HU-03, HU-04, HU-10, HU-11
- [x] **T-401** `[TIER: MEDIUM | Sonnet/Standard]` — Read services y queries: resumen de inventario (valorización, stock bajo), Stock Ledger por producto, lista/detalle de compras y ventas.
- [x] **T-402** `[TIER: LOW | Haiku/Flash]` — Endpoints de consulta + tests de integración.
- [x] **T-403** `[TIER: MEDIUM | Sonnet/Standard]` — Frontend: panel de inventario, ledger, listas y detalles + tests.

## Incremento 5 (P2) — Anulaciones · HU-09, HU-07
- [x] **T-501** `[TIER: MEDIUM | Sonnet/Standard]` — `CancelSale` y `CancelPurchase` con bloqueo del documento, movimientos compensatorios y RN-03/RN-07/RN-12.
- [ ] **T-502 (QA)** `[TIER: MEDIUM | Sonnet/Standard]` — Tests (doble anulación, stock insuficiente para revertir, anulaciones concurrentes) y frontend (botón Anular con motivo).

## Incremento 6 (P3) — Ajustes · HU-05
- [ ] **T-601** `[TIER: MEDIUM | Sonnet/Standard]` — `CreateInventoryAdjustment` (In recalcula costo; Out al costo vigente), endpoint, tests y formulario.

## Cierre (Gate 3)
- [ ] **T-901 (QA)** `[TIER: MEDIUM | Sonnet/Standard]` — Verificación de criterios Given/When/Then, cobertura y tabla de RN → test en `DECISIONS.md`.
- [ ] **T-902** `[TIER: LOW | Haiku/Flash]` — `README.md` final (pasos, qué funciona, qué quedó pendiente).
