# Decisiones de Diseño, Arquitectura y Uso de IA

Documento vivo que consolida el planteamiento, modelo de datos, reglas de negocio, trade-offs técnicos y el registro real de uso de IA durante el desarrollo.

---

## 1. Planteamiento y descomposición del problema

- **Cómo entendí el problema:** el enunciado no fija pantallas ni funciones; lo que define a un sistema de inventario, compras y ventas es que **el stock sea siempre correcto y explicable**. Por eso el eje del diseño no son las pantallas sino un libro de movimientos (**Stock Ledger**) por el que pasa todo cambio de stock, con reglas que impiden que el inventario quede negativo, inconsistente o sin trazabilidad.
- **Objetivo del MVP:** un flujo completo y demostrable *catálogo → compra → stock y costo → venta → anulación*, con reglas de negocio sólidas y probadas, antes que muchas funciones a medias.
- **Descomposición:** 4 módulos (`catalog`, `inventory`, `purchases`, `sales`), 11 historias de usuario (HU-01 a HU-11) con criterios Given/When/Then y 12 reglas de negocio (RN-01 a RN-12). Detalle en `openspec/changes/mvp-inventory-purchases-sales/`.
- **Priorización:** incrementos demostrables (P1 catálogo → compras → ventas → consultas; P2 anulaciones; P3 ajustes). Cada incremento cierra con código, pruebas y commit.
- **Método de trabajo:** Spec-Driven Development (OpenSpec) con puertas de aprobación humana: alcance (Gate 1), arquitectura y datos (Gate 2) y verificación (Gate 3).
- **Fuera de alcance deliberado:** autenticación, multiempresa, varias bodegas, impuestos, multimoneda, mensajería distribuida y despliegue en la nube.

---

## 2. Esquema de datos
*(Diseño completo, con columnas y constraints, en `openspec/changes/mvp-inventory-purchases-sales/design.md`)*

### Entidades y relaciones
Cada módulo tiene su propio schema de PostgreSQL (`catalog`, `inventory`, `purchasing`, `sales`) dentro de una sola base y un solo `DbContext`.

- **Catálogo (`catalog`):** `products` (SKU único normalizado, precio de venta, umbral de stock mínimo), `suppliers` y `customers` (desactivables, nunca se borran).
- **Saldo de inventario (`inventory`):** `product_stocks` (1:1 con productos): saldo materializado `current_stock` / `average_cost` que solo cambia mediante movimientos del ledger. Es la fila que se bloquea para controlar la concurrencia.
- **Documentos (`purchasing`, `sales`):** `purchases` → `purchase_lines` y `sales` → `sale_lines` (1:N). Cada documento nace `Confirmed` y solo puede pasar a `Cancelled`. Las líneas de venta congelan `unit_price` y `unit_cost_snapshot`. `UNIQUE(documento, producto)` impide productos repetidos.
- **Ajustes (`inventory`):** `inventory_adjustments`, un producto por ajuste, con motivo obligatorio.
- **Stock Ledger (`inventory`):** `stock_movements`, solo inserción (un trigger bloquea `UPDATE`/`DELETE`). Cada movimiento tiene un tipo del enumerado cerrado `StockMovementType`, saldo y costo promedio resultantes, y **exactamente un** documento origen (tres FK opcionales + `CHECK num_nonnulls = 1`).

### Diagrama ER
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
```

---

## 3. Reglas de negocio implementadas
*(Trazabilidad con `openspec/` y pruebas automatizadas. La columna de tests se completa en la fase de QA)*

| ID | Regla de negocio | Dónde se aplica | Test que la verifica |
| :--- | :--- | :--- | :--- |
| RN-01 | SKU único, sin distinguir mayúsculas ni espacios | Application (normalización en el handler) + `UNIQUE(sku)` | *(QA)* |
| RN-02 | El stock solo cambia mediante movimientos del Stock Ledger | Application (`IInventoryService.Receive/Issue`, único que modifica `product_stocks`) | *(QA)* |
| RN-03 | El stock nunca queda negativo | Application (`InventoryService.Issue`) + `CHECK(current_stock >= 0)` | *(QA)* |
| RN-04 | Documento, stock, costo y ledger en una sola transacción | Application (`TransactionBehavior` del dispatcher) | *(QA)* |
| RN-05 | Costo promedio ponderado en cada entrada | Application (`WeightedAverageCostCalculator`) | *(QA)* |
| RN-06 | Precio y costo congelados en cada línea de venta | Application (`CreateSaleHandler`) | *(QA)* |
| RN-07 | Documentos y movimientos inmutables; anulación por compensación | Application (handlers de anulación) + trigger en BD | *(QA)* |
| RN-08 | Ventas concurrentes no sobrevenden el último stock | Infrastructure (`ProductStockRepository.GetForUpdateAsync`: `FOR UPDATE` ordenado) | *(QA)* |
| RN-09 | Cantidades `> 0`, precios y costos `>= 0` | Application (validadores FluentValidation) + `CHECK` en BD | *(QA)* |
| RN-10 | No operar con productos, proveedores o clientes inactivos | Application (handlers vía `ICatalogLookup`) | *(QA)* |
| RN-11 | Tipos de movimiento cerrados (`StockMovementType`) | Enum en Domain + `CHECK` en BD | *(QA)* |
| RN-12 | Las salidas no alteran el costo promedio | Application (`InventoryService.Issue`) | *(QA)* |

---

## 4. Decisiones técnicas importantes (ADR resumidos)

| Decisión | Por qué se eligió | Alternativas descartadas |
| :--- | :--- | :--- |
| Spec-Driven Development (OpenSpec) + flujo multiagente | Trazabilidad entre negocio, arquitectura y código; optimización de tokens por complejidad de tarea. | Prompting ad-hoc sin especificaciones versionadas. |
| **Stock Ledger** como nombre del libro de movimientos de inventario (en lugar de "Kardex"), con un enumerado cerrado `StockMovementType` (`PurchaseIn`, `PurchaseCancelOut`, `SaleOut`, `SaleCancelIn`, `AdjustmentIn`, `AdjustmentOut`). *Decisión propia (no sugerida por la IA).* | Es el término estándar en inglés, que es el idioma del código; evita mezclar "Kardex" con nombres en inglés en tablas, clases y endpoints. El enumerado cerrado impide tipos de movimiento libres y hace verificables los efectos de cada tipo sobre stock y costo (RN-11). | Mantener "Kardex" (mezcla de idiomas en el código); tipo de movimiento como texto libre (sin garantía de integridad). |
| **Política de idioma:** código, UI, mensajes del sistema, tablas/columnas SQL, endpoints, pruebas, nombres de archivo y commits en **inglés**; OpenSpec (`openspec/`), `DECISIONS.md` y `README.md` en **español**. *Decisión propia.* | El código y su historial quedan en el idioma técnico estándar; la documentación funcional queda en el idioma del negocio y del equipo evaluador. | Todo en español (nombres de código inconsistentes con librerías y frameworks); todo en inglés (dificulta la revisión funcional del negocio). |
| Documento de decisiones nombrado `DECISIONS.md` (el enunciado propone `DECISIONES.md` solo como ejemplo). *Decisión propia.* | Coherente con la política de nombres de archivo en inglés. | `DECISIONES.md`. |
| Se rechaza (400) un mismo producto repetido en varias líneas de una compra o venta. | Fusionar líneas con costos distintos obligaría al sistema a decidir en silencio qué costo usar, alterando el costo promedio sin que el usuario lo vea. | Fusionar automáticamente las líneas; permitir líneas repetidas. |
| Costo en ajustes y anulaciones: las entradas (`PurchaseIn`, `SaleCancelIn`, `AdjustmentIn`) recalculan el costo promedio ponderado; las salidas (`SaleOut`, `PurchaseCancelOut`, `AdjustmentOut`) no lo modifican y se registran al costo vigente o al costo original del documento (RN-05, RN-11, RN-12). | Método de costo promedio ponderado móvil, simple de explicar y de probar. | Recalcular el promedio en salidas (no es correcto para el promedio ponderado); FIFO/LIFO (fuera del alcance de 24 h). |
| **Priorizar por incrementos demostrables en lugar de recortar alcance** (P1 catálogo → compras → ventas → consultas; P2 anulaciones; P3 ajustes). Ver §6 de `proposal.md`. | El enunciado valora más algo pequeño que funcione bien que algo grande a medias. Cada incremento cierra con código, pruebas y commit, de modo que en cualquier momento hay un sistema funcionando y lo no alcanzado queda declarado como pendiente. | Recortar HU de la spec desde el inicio (pierde el diseño completo del dominio); implementar por capas (toda la BD, luego toda la API, luego todo el frontend), que no deja nada demostrable hasta el final. |
| Consulta de compras y ventas como HU propias (HU-10, HU-11) y datos semilla para la demo. | Sin lista y detalle de documentos no hay dónde anular ni cómo verificar los precios congelados; sin semilla, la demo arranca vacía. | Dejar la consulta implícita en las HU de registro. |
| Bloqueo pesimista `SELECT ... FOR UPDATE` de `inventory.product_stocks`, ordenado por id de producto, dentro de la transacción (RN-08). | Resultado determinista ante ventas simultáneas (una se confirma, la otra recibe 409) sin lógica de reintento; el orden por id evita interbloqueos. | Concurrencia optimista con `xmin` y reintentos; nivel de aislamiento `SERIALIZABLE` global. |
| Saldo materializado en `inventory.product_stocks` (1:1 con productos), actualizado en la misma transacción que el movimiento del ledger. | Permite bloquear y validar un único valor; el módulo Inventario es dueño del stock y el bloqueo no interfiere con la edición del catálogo. | Calcular el stock sumando el ledger en cada consulta; guardar el stock dentro de `catalog.products`. |
| Integridad en la base de datos como segunda barrera (`CHECK`, `UNIQUE`, FK reales en el ledger, trigger de inmutabilidad). | Si un bug del código salta una regla, PostgreSQL la frena. | Validar solo en código; referencia polimórfica sin FK en el ledger. |
| **Arquitectura backend: Monolito Modular con Clean Architecture en N capas** (Presentación, Aplicación, Infraestructura, Dominio), **Minimal APIs**, **CQRS con un dispatcher/mediator propio** (sin MediatR) y **repositorio genérico con Unit of Work**, sobre EF Core 10 + Npgsql. *Decisión propia, no negociable (Gate 2).* | Un MVP no debe quedar sin capacidad de crecer: los módulos (catálogo, inventario, compras, ventas) quedan aislados y pueden evolucionar o extraerse; las capas separan las reglas de negocio de los detalles técnicos; CQRS separa escrituras transaccionales de lecturas; el dispatcher propio evita depender de una librería con licencia comercial y deja explícito el pipeline (validación, transacción). | Arquitectura de 2 proyectos (`Domain` + `Api` con slices por feature) propuesta por la IA; MediatR. |
| **Estructura del monolito modular:** un proyecto por capa (`Siesa.Business.Domain`, `.Application`, `.Infrastructure`, `.Api`), nombrados solo por capa; **ningún módulo tiene proyecto propio**: los módulos son carpetas del CQRS en `Application/Modules/<Módulo>` (y carpetas espejo en Domain e Infrastructure); los límites entre capas y entre módulos se verifican con pruebas de arquitectura (NetArchTest). Los módulos se comunican solo mediante contratos (`Contracts`) de forma síncrona y en proceso. *Contrapropuesta de la IA aceptada por el humano.* | Separación por capas garantizada por el compilador y separación por módulos garantizada por pruebas, sin el costo de ~19 proyectos. | Un proyecto por módulo y por capa. |
| **Un solo `DbContext` con un schema de PostgreSQL por módulo.** *Contrapropuesta de la IA aceptada por el humano.* | Una venta toca Sales e Inventory: con un solo contexto la transacción es nativa (RN-04) y los datos de cada módulo quedan separados por schema. | Un `DbContext` por módulo (exige compartir conexión y transacción manualmente). |
| **Dominio con entidades, enums y elementos propios del negocio; reglas de negocio, commands, queries, servicios y DTOs en Application; Infrastructure solo con acceso a la base de datos.** *Decisión propia.* | Las reglas quedan en una sola capa, testeable con unit tests y mocks de los repositorios, sin depender de la base de datos. | Dominio rico con las reglas dentro de las entidades (propuesto inicialmente por la IA). |
| Pipeline del dispatcher: `ValidationBehavior` (FluentValidation) para todo y `TransactionBehavior` solo para commands; repositorios específicos que extienden al genérico y *read services* para las queries. *Contrapropuesta de la IA aceptada.* | RN-04 se resuelve en un único punto; Application no depende de EF (sin `IQueryable`); las lecturas se proyectan directo a DTO. | Transacciones en cada handler; exponer `IQueryable` desde el repositorio genérico. |
| Pruebas de integración con Testcontainers (PostgreSQL real). | Las reglas de transacción, bloqueo y constraints solo se verifican contra el motor real. | EF InMemory o SQLite (no soportan `FOR UPDATE` ni las mismas constraints). |
| **Frontend con Clean Architecture** (dominio, aplicación, infraestructura y presentación) aplicando SOLID al máximo posible. *Decisión propia.* | Las reglas y casos de uso de la UI no dependen de React ni del cliente HTTP; las dependencias se invierten mediante interfaces, lo que facilita las pruebas. | Componentes que llaman directamente a la API. |
| **UI con Bootstrap 5 sobre el template CoreUI Free React Admin Template (licencia MIT).** *Bootstrap: decisión propia; CoreUI: contrapropuesta de la IA aceptada.* | Base visual de dashboard profesional, compatible con Bootstrap y con una licencia que permite publicarlo en un repositorio público (ver §7). | Apex Dashboard (de pago, Next.js + Tailwind/shadcn, licencia que prohíbe redistribuir); Mantine; layout propio con react-bootstrap. |
| Migraciones y semilla automáticas al arrancar en Development; el stock semilla entra por una compra real. | Menos pasos en el README; la semilla respeta las mismas reglas (RN-02, RN-05). | Script SQL manual; insertar stock directo en la tabla. |
| **Calidad obligatoria por HU:** pruebas unitarias con xUnit al **100 % de cobertura en las capas de Aplicación e Infraestructura** del backend; **una prueba de integración por cada endpoint** creado; **mínimo 80 % de cobertura en el frontend React**. Las pruebas se escriben junto con cada HU, no al final. *Decisión propia.* | Las reglas de negocio son el 30 % de la evaluación: cada una debe quedar demostrada por pruebas; cada endpoint queda probado de punta a punta. | Probar solo las reglas críticas al final del desarrollo. |
| Medición de cobertura: se excluyen solo `Migrations/` y el `ModelSnapshot` generados por EF Core (`[ExcludeFromCodeCoverage]`). Infrastructure se prueba contra PostgreSQL real con Testcontainers. El CI falla si no se cumplen los umbrales. *Contrapropuesta de la IA aceptada.* | Es código generado por la herramienta, no escrito por el equipo; sin esta exclusión el 100 % no es alcanzable ni significativo. | Medir también el código generado; probar Infrastructure con EF InMemory. |
| **Ejecución del backend en contenedores Docker** (API con `Dockerfile` multi-stage en `docker-compose.yml`; pruebas con `scripts/test-backend.ps1` dentro de `mcr.microsoft.com/dotnet/sdk:10.0`, con el socket de Docker montado para Testcontainers). *Decisión propia ante el bloqueo del equipo.* | En el equipo de desarrollo, **Windows Smart App Control** (política `0283ac0f…`) bloquea cargar cualquier DLL compilado localmente y no firmado ("did not meet the Enterprise signing level requirements"). Ejecutar en contenedores Linux evita depender de ese control sin desactivar la seguridad del equipo, y deja el sistema reproducible en cualquier máquina con Docker. | Desactivar Smart App Control (en algunas versiones de Windows no se puede reactivar sin reinstalar); firmar los ensamblados con un certificado. |
| Paquetes NuGet fijados a la línea **10.x** (EF Core 10.0.15, Npgsql 10.0.4, ...). | Ya existe .NET 11 y NuGet propone por defecto versiones 11.x, incompatibles con `net10.0`, que es el stack obligatorio. | Versiones flotantes. |
| **SKU inmutable después de crear el producto** (HU-01): `PUT /api/products/{id}` no acepta SKU y la UI lo muestra deshabilitado. *Propuesta de la IA durante la implementación.* | El SKU identifica el producto en compras, ventas y el Stock Ledger; cambiarlo rompería la trazabilidad de documentos ya emitidos. | Permitir editar el SKU validando unicidad. |
| **Los handlers pueden hacer `SaveChangesAsync` dentro de la transacción activa**; solo el `TransactionBehavior` abre, confirma o revierte (ajuste a la restricción #3 de `design.md`). *Propuesta de la IA durante HU-01.* | Con ids `identity` generados por PostgreSQL, crear el producto y luego su `ProductStock` (y más adelante un documento y sus movimientos) exige conocer el id antes del commit. Todo sigue en una sola transacción (RN-04). | Ids generados en la aplicación (GUID/HiLo); navegaciones entre entidades de módulos distintos. |
| Proveedores y clientes comparten una clase base `BusinessPartner` y handlers genéricos abstractos; cada uno tiene su tabla, sus commands y un handler sellado por command (HU-02). | Misma forma y mismas reglas: se evita duplicar código sin mezclar los datos en una tabla con discriminador. | Tabla única `partners` con tipo; duplicar todo el código por entidad. |
| Contrato `ICatalogLookup` (T-115): otros módulos validan productos y terceros con él; responde 404 si no existe y 422 si está inactivo (RN-10). Una prueba de arquitectura impide que un módulo use algo de otro fuera de su carpeta `Contracts`. | Los límites del monolito modular quedan verificados por pruebas, no solo por convención. | Consultar directamente los repositorios de otro módulo. |
| `IInventoryService` expone solo `ReceiveAsync` (entradas: recalculan el costo promedio) e `IssueAsync` (salidas: validan stock y no tocan el costo); ambos bloquean con `FOR UPDATE` y escriben el movimiento del ledger junto con el saldo. *Propuesta de la IA (HU-06).* | Un único punto de cambio de stock hace verificables RN-02, RN-03, RN-05, RN-08 y RN-12 con pocas pruebas. | Que cada módulo actualice `product_stocks` directamente. |
| La venta congela `UnitPrice` desde el catálogo y `UnitCostSnapshot` desde el costo promedio devuelto por `IssueAsync` (dentro del mismo bloqueo); el cliente solo envía producto y cantidad. El 409 de stock insuficiente nombra el SKU de cada línea faltante. *Propuesta de la IA (HU-08).* | El precio no puede ser manipulado por el cliente y el costo congelado es exactamente el del momento de la salida (RN-06, RN-12). | Recibir el precio desde el formulario; leer el costo antes de bloquear el stock. |
| El panel de inventario recibe saldos crudos y Application calcula `inventoryValue` (redondeo a 2 decimales) y `lowStock` (`currentStock <= minStockThreshold`, igual que la UI). Los números de documento (`PUR-`, `SAL-`, `ADJ-`) se centralizan en `Application/Common/DocumentNumbers` para que el ledger etiquete referencias sin depender de otros módulos. *Propuesta de la IA (HU-03, HU-04).* | Las reglas quedan en Application y con pruebas unitarias; se respeta la frontera de módulos. | Calcular en SQL dentro del read service; que Inventory referencie `PurchaseNumbers` y `SaleNumbers`. |
| Las anulaciones bloquean primero el documento (`SELECT ... FOR UPDATE` en `IPurchaseRepository`/`ISaleRepository`) y luego los saldos; el motivo es obligatorio (máx. 500, regla compartida `CancellationRules`). `PurchaseCancelOut` sale al costo de la línea original sin tocar el promedio (RN-12) y su 409 reescribe el mensaje como `Cannot cancel purchase: insufficient stock to reverse ...`; `SaleCancelIn` entra al `unitCostSnapshot` y se promedia como entrada (RN-05). `ICatalogLookup.GetSkusAsync` da el SKU aunque el producto esté inactivo. *Propuesta de la IA (HU-07, HU-09).* | Dos anulaciones simultáneas del mismo documento quedan serializadas: una responde 200 y la otra 409, sin duplicar movimientos (probado con concurrencia real). | Revisar el estado sin bloqueo (carrera: doble devolución de stock). |
| `stock_movements` nace con las tres columnas de documento (`purchase_id`, `sale_id`, `inventory_adjustment_id`) y el `CHECK num_nonnulls = 1`; las FK a ventas y ajustes se agregan cuando existan esas tablas. Número de documento visible `PUR-000001` / `SAL-000001` derivado del id. | El ledger queda completo desde el primer incremento sin migraciones que cambien su forma. | Columna polimórfica `source_type` + `source_id` sin FK. |
| Costo unitario de compra con máximo 2 decimales (validado); el costo promedio se guarda con 4 (RN-05). | Coincide con `numeric(18,2)` de `purchase_lines` y evita redondeos silenciosos. | Aceptar más decimales y redondear sin avisar. |
| Migraciones de EF Core generadas en Docker con `scripts/add-migration.ps1` y un `IDesignTimeDbContextFactory`. | `dotnet ef` tampoco puede cargar los ensamblados en el equipo por Smart App Control; el script corre la herramienta en el SDK de .NET 10 y copia solo la carpeta `Migrations`. | Escribir las migraciones a mano. |
| *(Detalle completo de trade-offs en `design.md` §5)* | | |

---

## 5. Supuestos de negocio
- Moneda única (sin multimoneda ni tasas de cambio).
- Una sola bodega / almacén lógico.
- *(Agregar supuestos aprobados en fase PO)*

---

## 6. Uso de IA (criterio, revisión y errores detectados)

### Estrategia de delegación y enrutamiento de modelos
Se estructuró un flujo multiagente con aprobación humana (*Human-in-the-Loop*) en cada puerta de fase:
- **PO / Analista / Arquitecto** (modelos de alto razonamiento): planteamiento, HUs, invariantes y diseño de datos.
- **Implementador** (enrutamiento por complejidad de subtarea): lógica core y transacciones en nivel intermedio; boilerplate, DTOs y UI simple en nivel ligero.
- **QA / Test Runner**: pruebas automatizadas sobre reglas críticas y casos borde.

### Registro real: qué delegué, qué revisé y en qué se equivocó la IA

| Fase / Fecha | Qué delegué a la IA | Qué revisé manualmente | En qué se equivocó la IA y cómo se corrigió |
| :--- | :--- | :--- | :--- |
| Fase PO / Analista | Redacción de `proposal.md` y de las HU-01 a HU-09 con criterios Given/When/Then. | Revisión de las specs contra el enunciado y entre sí. | Códigos HTTP ambiguos (`409 / 422`) en el ajuste de salida → se fijó `409`. Redacción confusa sobre líneas duplicadas → se reescribió la regla explícita de rechazo. No se definía el costo de los ajustes ni el efecto de las anulaciones sobre el costo promedio → RN-11 y RN-12. El Stock Ledger de HU-04 no cubría todos los tipos de movimiento → se añadió un escenario con los seis tipos. |
| Fase Arquitecto (Gate 2) | Primera versión de `design.md`: esquema, arquitectura, contratos API y restricciones. | Arquitectura propuesta contra el estándar de trabajo propio. | La IA propuso un backend de 2 proyectos sin repositorios ni mediator, priorizando la velocidad. **Se rechazó en el Gate 2**: se impuso Monolito Modular + Clean Architecture N capas + CQRS con dispatcher propio + repositorio genérico con UoW, para que el MVP pueda crecer. También se fijaron las metas de cobertura de pruebas. |
| Implementación (frontend base) | Proyecto Vite + React + TS, layout CoreUI en TSX, Clean Architecture y pruebas. | Build, lint, pruebas y la app en el navegador contra la API. | La plantilla de CoreUI es JavaScript con Redux: en lugar de copiarla tal cual, la IA portó solo el layout a TSX y reemplazó Redux por un Context. Las pruebas detectaron que jsdom no implementa `matchMedia` (usado por CoreUI para el tema) y que MSW 3 renombró `onUnhandledRequest` a `onUnhandledFrame` (el build de TypeScript lo detectó). |
| Fase Arquitecto (template UI) | Verificar el template de dashboard solicitado (Apex Dashboard). | Licencia y stack del template. | La IA verificó que Apex Dashboard es de pago, está construido sobre Next.js 16 + Tailwind/shadcn (no Bootstrap) y su licencia prohíbe redistribuirlo, lo cual choca con publicarlo en un repositorio público. Se escaló al humano, que aceptó la contrapropuesta de usar CoreUI Free React Admin Template (MIT, Bootstrap 5). |
| Implementación (Incremento 0) | Dispatcher, behaviors, Unit of Work y sus pruebas. | Ejecución de las pruebas y lectura del informe de cobertura. | **Bug detectado por las pruebas:** el `ValidationBehavior` generado reutilizaba un único `ValidationContext` para todos los validadores y FluentValidation acumula fallos en el contexto, así que los errores salían duplicados → un contexto nuevo por validador. **Error en la medición de cobertura:** la IA configuró coverlet excluyendo `CompilerGeneratedAttribute`, lo que descartaba silenciosamente los métodos `async` (behaviors incluidos) e inflaba la cobertura → se quitó la exclusión y se volvió a medir. También propuso paquetes 11.x incompatibles con .NET 10 → se fijaron a 10.x. |
| Implementación HU-01 (productos) | Entidades, configuraciones EF, commands/queries, endpoints, página de productos y sus pruebas. | Migración generada, cobertura (Application e Infrastructure 100 %, frontend > 95 %) y flujo de alta en el navegador contra la API real. | El diseño aprobado prohibía `SaveChanges` en los handlers, pero crear el producto y su `ProductStock` exige el id generado → se ajustó la restricción #3 (ver §4). La primera corrida dejó sin cubrir la rama de `UnitOfWork` que relanza errores de base distintos de `UNIQUE`/`CHECK` → se agregó la prueba con una violación de FK. |
| Implementación HU-02 (proveedores y clientes) | Entidades, handlers genéricos, endpoints, `ICatalogLookup`, regla de arquitectura de módulos, páginas y pruebas. | Prueba manual del API con `curl` además de las automáticas. | **Mensaje de validación duplicado:** con un nombre de solo espacios, `NotEmpty` y una regla `Must` redundante generada por la IA reportaban dos veces "Name is required."; las pruebas no lo detectaban porque solo verificaban que existiera el error. Se eliminó la regla redundante, se agregó `CascadeMode.Stop` y las pruebas ahora exigen un único mensaje. |
| Implementación HU-06 (compras + Stock Ledger) | Inventario (Receive/Issue, costo promedio, bloqueo), compras, trigger de inmutabilidad, semilla, formulario con líneas dinámicas y pruebas. | Migración (SQL del trigger), prueba de bloqueo con `lock_timeout`, la semilla en una base vacía y el flujo de compra en el navegador. | En el trigger escrito a mano la IA usó `%%` en `RAISE EXCEPTION`, lo que habría fallado por "too many parameters" → se corrigió a `%` antes de ejecutarlo. La prueba de bloqueo esperaba `PostgresException`, pero EF la envuelve en `InvalidOperationException` → la prueba ahora busca la causa raíz `55P03`. Las pruebas de UI fallaban por una carrera (opciones del proveedor cargan en forma asíncrona) → se espera a que existan las opciones. |
| Implementación HU-08 (ventas) | Entidades y migración de ventas, `CreateSale`, endpoint, lectura y formulario de venta con precio de solo lectura. | Prueba de concurrencia real (dos POST simultáneos sobre el último stock → un 201 y un 409), atomicidad multi-ítem y precio congelado tras cambiar el catálogo. | El mensaje de stock insuficiente mostraba el id interno del producto, poco útil para el usuario → se agregó la etiqueta (SKU) opcional a `StockIssue` y se ajustó su prueba unitaria. |
| Implementación HU-03, HU-04, HU-10, HU-11 (consultas) | Read services, queries y endpoints de inventario, ledger y listas; páginas de inventario, ledger, listas y detalles con rutas ocultas en el menú. | Pruebas de integración de cada endpoint, filtros combinados y enlaces del ledger a su documento. | La prueba de arquitectura usaba `ResideInNamespaceStartingWith("...Modules.X.")` y por eso **no evaluaba** los módulos sin subcarpetas (Purchasing, Sales) → se cambió a una expresión regular que incluye el namespace raíz del módulo. Una prueba unitaria esperaba 404, pero NSubstitute devuelve una lista vacía por defecto en lugar de `null` → se configura `null` explícitamente. |
| Implementación HU-07, HU-09 (anulaciones) | Comandos, repositorios con bloqueo del documento, endpoints `/cancel` y botón Anular con motivo en los detalles. | Prueba de concurrencia de doble anulación, mensaje 409 de compra con stock vendido y ledger completo `10, 7, 10` (HU-04.1). | La regla compartida del motivo usaba `IRuleBuilder` y `Cascade` no compilaba (CS0411) → se tipó como `IRuleBuilderInitial`. |
| Andamiaje | Generación de la estructura OpenSpec, los roles de agentes y la gobernanza. | Consistencia de nombres y referencias. | Referencias a `DECISIONES.md` cuando el archivo es `DECISIONS.md`; la convención de specs del orquestador (`hu-*.md`) contradecía la del analista (`<module>.md`) → se unificó en un archivo por módulo. |

---

## 7. Código y recursos de terceros
| Recurso | Uso en el proyecto | Licencia |
| :--- | :--- | :--- |
| [CoreUI Free React Admin Template](https://github.com/coreui/coreui-free-react-admin-template) v5.7.0 | Base del layout del frontend: `style.scss` y `_simplebar.scss` adaptados, y `AppSidebar`, `AppHeader` y `DefaultLayout` portados de JSX a TSX (sin Redux; el estado del sidebar pasó a un React Context). No se usan sus vistas de ejemplo; las páginas del sistema son propias. Cada archivo adaptado lo indica en su encabezado. | MIT |
| Librerías CoreUI (`@coreui/coreui`, `@coreui/react`, `@coreui/icons`, `@coreui/icons-react`) | Componentes Bootstrap 5 de la UI. | MIT (iconos: CC BY 4.0 / MIT) |
