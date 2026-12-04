# Siesa Business — Sistema de Inventario, Compras y Ventas

Sistema web para la gestión de inventario, compras y ventas desarrollado con `.NET 10`, `React + TypeScript` y `PostgreSQL`, siguiendo una metodología **Spec-Driven Development (OpenSpec)** y gobernanza de ingeniería en GitHub.

## Requisitos previos
- [.NET 10 SDK](https://dotnet.microsoft.com/) (`dotnet --version` >= 10.0)
- [Node.js](https://nodejs.org/) (v20+ recomendado)
- PostgreSQL 16+ (local o mediante Docker)

## Cómo levantar el sistema paso a paso

> El backend se ejecuta en contenedores Docker. En el equipo de desarrollo, Windows Smart App Control bloquea los ensamblados .NET compilados localmente (ver `DECISIONS.md`), y Docker hace que el sistema sea reproducible en cualquier máquina.

1. **Variables de entorno** (las credenciales y la URL del API no se versionan: los archivos `.env` están en `.gitignore`)
   ```powershell
   Copy-Item src/backend/.env.example src/backend/.env
   Copy-Item src/frontend/.env.example src/frontend/.env
   ```
   - `src/backend/.env`: usuario, contraseña y base de PostgreSQL, y la cadena de conexión de la API (`ConnectionStrings__BusinessDb`). Cambiar `change_me` por una contraseña propia, la misma en `POSTGRES_PASSWORD` y en la cadena de conexión.
   - `src/frontend/.env`: `API_URL`, la dirección a la que el servidor de desarrollo de Vite redirige `/api`. No se incluye en el código que llega al navegador.
2. **Base de datos y API (PostgreSQL 17 + .NET 10)**
   ```powershell
   docker compose up -d --build
   ```
   - API: http://localhost:5127 · Salud: http://localhost:5127/api/health · Documentación interactiva (Scalar): http://localhost:5127/scalar/v1
   - Las migraciones se aplican solas al arrancar (entorno Development).
3. **Frontend (React + TypeScript)**
   ```powershell
   cd src/frontend
   npm install
   npm run dev
   ```
   - Abrir http://localhost:5173 (Vite redirige `/api` a la dirección de `API_URL`, por defecto el puerto 5127).
4. **Pruebas automatizadas del backend** (unitarias, de Infrastructure, de integración y de arquitectura, con informe de cobertura)
   ```powershell
   ./scripts/test-backend.ps1
   ```
   El informe HTML queda en `TestResults/coverage/index.html`.
5. **Pruebas del frontend** (Vitest + React Testing Library + MSW, umbral de cobertura 80 %)
   ```powershell
   cd src/frontend
   npm run coverage
   ```

**Sin Docker para la API:** con .NET 10 SDK y un PostgreSQL local, definir la variable de entorno `ConnectionStrings__BusinessDb` (con `Host=localhost`) en la terminal y ejecutar `dotnet run --project src/backend/src/Siesa.Business.Api`. La cadena de conexión no está en `appsettings`.

## Estado actual

### Qué funciona
Las 11 historias de usuario (HU-01 a HU-11) están implementadas de punta a punta (API, base de datos y pantalla) y probadas:

| Área | Funcionalidad | Pantalla |
| :--- | :--- | :--- |
| Catálogo | Productos con SKU único normalizado (HU-01); proveedores y clientes (HU-02); activar/desactivar | *Products*, *Suppliers*, *Customers* |
| Inventario | Panel con stock, costo promedio, valorización y alerta de stock bajo (HU-03); Stock Ledger por producto con enlace al documento origen (HU-04); ajustes manuales de entrada/salida con motivo (HU-05) | *Inventory* → SKU (ledger) y botón *Adjust* |
| Compras | Registro con varias líneas y costo promedio ponderado (HU-06); anulación con motivo y movimiento compensatorio (HU-07); listado con filtros y detalle (HU-10) | *Purchases* (botón *New purchase*) |
| Ventas | Registro con precio y costo congelados y validación de stock (HU-08); anulación con devolución al inventario (HU-09); listado con filtros y detalle (HU-11) | *Sales* (botón *New sale*) |

Garantías de negocio verificadas con pruebas automatizadas (ver la tabla RN → test en `DECISIONS.md` §3):
- Operaciones atómicas en una sola transacción de PostgreSQL (RN-04): si una línea falla, no cambia nada.
- Stock nunca negativo y **sin sobreventa concurrente** (RN-03, RN-08): dos ventas simultáneas del último stock → una 201 y otra 409; dos anulaciones simultáneas → una 200 y otra 409.
- Stock Ledger inmutable (trigger en BD) y anulaciones por compensación (RN-07).

Pruebas al cierre:

| Suite | Pruebas | Cobertura |
| :--- | :--- | :--- |
| Backend · unitarias (Application) | 130 | Application 100 % |
| Backend · Infrastructure (PostgreSQL real con Testcontainers) | 35 | Infrastructure 100 % (sin migraciones) |
| Backend · integración (un test o más por endpoint) | 52 | Api 96.8 % |
| Backend · arquitectura (capas y fronteras de módulos) | 9 | — |
| Frontend · Vitest + Testing Library + MSW | 96 | 97.8 % de líneas (umbral 80 %) |

La base se llena sola en Development con datos de demostración (6 productos, 2 proveedores, 2 clientes y una compra inicial) si no hay productos.

### Qué quedó pendiente
- **Fuera de alcance por decisión** (`AGENTS.md`): autenticación/autorización, multiempresa, mensajería distribuida y despliegue en la nube.
- **Paginación** de listados (el MVP devuelve todo, del más reciente al más antiguo).
- **Consulta individual de ajustes**: un ajuste se consulta en el Stock Ledger del producto (el `Location` del 201 apunta allí).
- Edición de documentos confirmados (por diseño no se editan: se anulan y se registran de nuevo, RN-07).

## Documentación clave
- [`DECISIONS.md`](./DECISIONS.md) — Planteamiento, esquema de datos, reglas de negocio, decisiones técnicas y uso de IA.
- [`docs/endpoints-y-flujos.md`](./docs/endpoints-y-flujos.md) — Reporte de endpoints, flujos de negocio y flujos de usuario disponibles.
- [`openspec/changes/mvp-inventory-purchases-sales/implementation.md`](./openspec/changes/mvp-inventory-purchases-sales/implementation.md) — Bitácora de qué se construyó en cada tarea y dónde.
- [`openspec/project.md`](./openspec/project.md) — Especificación raíz del proyecto.
- [`.github/COMMIT_CONVENTION.md`](./.github/COMMIT_CONVENTION.md) — Convenciones de commits y ramas.
