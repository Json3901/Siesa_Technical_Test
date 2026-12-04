# Siesa Business — Sistema de Inventario, Compras y Ventas

Sistema web para la gestión de inventario, compras y ventas desarrollado con `.NET 10`, `React + TypeScript` y `PostgreSQL`, siguiendo una metodología **Spec-Driven Development (OpenSpec)** y gobernanza de ingeniería en GitHub.

## Requisitos previos
- [.NET 10 SDK](https://dotnet.microsoft.com/) (`dotnet --version` >= 10.0)
- [Node.js](https://nodejs.org/) (v20+ recomendado)
- PostgreSQL 16+ (local o mediante Docker)

## Cómo levantar el sistema paso a paso

> *(Se completará al finalizar el scaffolding del Arquitecto)*

1. **Base de datos (PostgreSQL)**
   ```bash
   docker compose up -d
   ```
2. **Backend (.NET 10)**
   ```bash
   cd src/backend
   dotnet restore
   dotnet ef database update
   dotnet run
   ```
3. **Frontend (React + TypeScript)**
   ```bash
   cd src/frontend
   npm install
   npm run dev
   ```
4. **Pruebas automatizadas**
   ```bash
   cd src/backend
   dotnet test
   ```

## Estado actual

### Qué funciona
- [x] Estructura base del repositorio, gobernanza GitHub y CI base.
- [x] Framework OpenSpec (`openspec/`) y definición de roles multiagente (`.agents/skills/`).
- [ ] Esquema de base de datos PostgreSQL y API `.NET 10`.
- [ ] Frontend `React + TypeScript`.
- [ ] Pruebas automatizadas de reglas de negocio críticas.

### Qué quedó pendiente
- *(Se actualizará antes de la entrega final)*

## Documentación clave
- [`DECISIONS.md`](./DECISIONS.md) — Planteamiento, esquema de datos, reglas de negocio, decisiones técnicas y uso de IA.
- [`openspec/project.md`](./openspec/project.md) — Especificación raíz del proyecto.
- [`.github/COMMIT_CONVENTION.md`](./.github/COMMIT_CONVENTION.md) — Convenciones de commits y ramas.
