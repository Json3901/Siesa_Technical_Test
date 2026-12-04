# Siesa Business — Sistema de Inventario, Compras y Ventas

Sistema web para la gestión de inventario, compras y ventas desarrollado con `.NET 10`, `React + TypeScript` y `PostgreSQL`, siguiendo una metodología **Spec-Driven Development (OpenSpec)** y gobernanza de ingeniería en GitHub.

## Requisitos previos
- [.NET 10 SDK](https://dotnet.microsoft.com/) (`dotnet --version` >= 10.0)
- [Node.js](https://nodejs.org/) (v20+ recomendado)
- PostgreSQL 16+ (local o mediante Docker)

## Cómo levantar el sistema paso a paso

> El backend se ejecuta en contenedores Docker. En el equipo de desarrollo, Windows Smart App Control bloquea los ensamblados .NET compilados localmente (ver `DECISIONS.md`), y Docker hace que el sistema sea reproducible en cualquier máquina.

1. **Base de datos y API (PostgreSQL 17 + .NET 10)**
   ```powershell
   docker compose up -d --build
   ```
   - API: http://localhost:5127 · Salud: http://localhost:5127/api/health · Documentación interactiva (Scalar): http://localhost:5127/scalar/v1
   - Las migraciones se aplican solas al arrancar (entorno Development).
2. **Frontend (React + TypeScript)**
   ```powershell
   cd src/frontend
   npm install
   npm run dev
   ```
   - Abrir http://localhost:5173 (Vite redirige `/api` a la API en el puerto 5127).
3. **Pruebas automatizadas del backend** (unitarias, de Infrastructure, de integración y de arquitectura, con informe de cobertura)
   ```powershell
   ./scripts/test-backend.ps1
   ```
   El informe HTML queda en `TestResults/coverage/index.html`.
4. **Pruebas del frontend** (Vitest + React Testing Library + MSW, umbral de cobertura 80 %)
   ```powershell
   cd src/frontend
   npm run coverage
   ```

**Sin Docker para la API:** con .NET 10 SDK y un PostgreSQL local, ajustar `ConnectionStrings:BusinessDb` en `src/backend/src/Siesa.Business.Api/appsettings.Development.json` y ejecutar `dotnet run --project src/backend/src/Siesa.Business.Api`.

## Estado actual

### Qué funciona
- [x] Estructura base del repositorio, gobernanza GitHub y CI base.
- [x] Framework OpenSpec (`openspec/`) y definición de roles multiagente (`.agents/skills/`).
- [x] Base del backend: monolito modular por capas, dispatcher CQRS propio, Unit of Work, manejo de errores (ProblemDetails), API y PostgreSQL en Docker.
- [ ] Módulos de negocio (catálogo, inventario, compras, ventas).
- [x] Base del frontend `React + TypeScript`: layout CoreUI (Bootstrap 5), Clean Architecture, panel de estado del sistema conectado a la API.
- [ ] Pruebas automatizadas de reglas de negocio críticas.

### Qué quedó pendiente
- *(Se actualizará antes de la entrega final)*

## Documentación clave
- [`DECISIONS.md`](./DECISIONS.md) — Planteamiento, esquema de datos, reglas de negocio, decisiones técnicas y uso de IA.
- [`openspec/project.md`](./openspec/project.md) — Especificación raíz del proyecto.
- [`.github/COMMIT_CONVENTION.md`](./.github/COMMIT_CONVENTION.md) — Convenciones de commits y ramas.
