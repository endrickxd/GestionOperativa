# Gestión Operativa — Facturación e Inventario (multi-rol)

Sistema web para administrar **productos e insumos**, **stock con alertas de mínimo**, **facturación con recibo en PDF**,
**reportes** y **usuarios con roles**. Backend en **.NET 8** (Clean Architecture + JWT) y front en **Angular 19**.

## Funcionalidades

| Módulo | Qué hace |
|---|---|
| Autenticación | Login con JWT, expiración, límite de intentos, sesión invalidada si el usuario se desactiva o cambia de rol |
| Productos / insumos | CRUD con validaciones, tipo (producto se vende, insumo es de uso interno), stock mínimo, desactivación lógica |
| Inventario | Entradas, salidas y ajustes (solo Administrador); historial filtrable por tipo y fechas; alertas bajo mínimo; export CSV |
| Facturación | Facturas con IVA configurable, descuento automático de stock, **PDF**, anulación con motivo (devuelve stock) |
| Clientes | CRUD con validaciones, búsqueda y paginación |
| Reportes | Dashboard, ventas por período (CSV), más vendidos, stock valorizado (CSV) |
| Usuarios | Alta, edición, activar/desactivar, restablecer contraseña, cambio de contraseña propia |

### Permisos por rol

| Acción | Administrador | Operador | Auditor |
|---|:-:|:-:|:-:|
| Consultar productos, clientes, facturas, inventario, dashboard | ✅ | ✅ | ✅ |
| Crear/editar productos y clientes | ✅ | ✅ | ❌ |
| Entradas y salidas de inventario, emitir facturas | ✅ | ✅ | ❌ |
| Ajustes de inventario, anular facturas, desactivar registros | ✅ | ❌ | ❌ |
| Reportes y exportaciones CSV | ✅ | ❌ | ✅ |
| Gestión de usuarios | ✅ | ❌ | ❌ |

## Arquitectura

```
src/
  GestionOperativa.Domain          Entidades y reglas de negocio (sin dependencias)
  GestionOperativa.Application     Casos de uso, DTOs, validadores (FluentValidation), interfaces
  GestionOperativa.Infrastructure  EF Core (SQL Server), JWT, BCrypt, PDF (QuestPDF), datos semilla
  GestionOperativa.Api             Controllers, seguridad, manejo global de errores, Swagger
tests/GestionOperativa.Tests       Pruebas xUnit de dominio y validaciones
frontend/                          Angular 19 (standalone, signals, formularios reactivos)
```

Dependencias: `Domain ← Application ← Infrastructure`, y `Api` referencia Application + Infrastructure.

Decisiones clave: el stock solo cambia mediante movimientos; las facturas son inmutables (solo se anulan);
las fechas se guardan en UTC; las reglas de negocio viven en el dominio; los errores de la API usan `ProblemDetails`.

## Requisitos

- [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20 o 22 LTS](https://nodejs.org/)
- SQL Server (Express o LocalDB)

## Ejecutar (PowerShell)

Opción rápida, desde la carpeta del proyecto:

```powershell
.\iniciar.ps1
```

Abre dos ventanas (API y front). O manualmente:

```powershell
# Terminal 1 — API  (http://localhost:5065, Swagger en /swagger)
dotnet run --project src/GestionOperativa.Api --launch-profile http

# Terminal 2 — Front  (http://localhost:4200)
cd frontend
npm install
npm start
```

Al primer arranque la API **crea la base de datos `GestionOperativaV2`** y carga datos de demostración
(productos, clientes y ~30 días de ventas).

### Usuarios de demostración

| Rol | Correo | Contraseña |
|---|---|---|
| Administrador | `admin@gestion.com` | `Admin123*` |
| Operador | `operador@gestion.com` | `Operador123*` |
| Auditor | `auditor@gestion.com` | `Auditor123*` |

### Otra instancia de SQL Server

Edita `ConnectionStrings:DefaultConnection` en `src/GestionOperativa.Api/appsettings.json`. Ejemplo LocalDB:

```
Server=(localdb)\MSSQLLocalDB;Database=GestionOperativaV2;Trusted_Connection=True;TrustServerCertificate=True
```

### Pruebas

```powershell
dotnet test
```

## Configuración

| Clave | Descripción |
|---|---|
| `Jwt:Key` | Clave de firma (mínimo 32 caracteres). En desarrollo está en `appsettings.Development.json` |
| `Facturacion:PorcentajeIva` | IVA aplicado (15 por defecto) |
| `Empresa:*` | Datos que se imprimen en el PDF |
| `Cors:Origins` | Orígenes permitidos para el front |
| `Database:UseMigrations` | `true` para usar migraciones de EF en lugar de `EnsureCreated` |
| `Seed:DatosDemo` | Carga datos de ejemplo (solo `true` en desarrollo) |
| `Seed:AdminPassword` | Contraseña del admin inicial si la BD está vacía |

### Migraciones (opcional)

```powershell
dotnet tool install --global dotnet-ef
dotnet ef migrations add Inicial --project src/GestionOperativa.Infrastructure --startup-project src/GestionOperativa.Api
# y en appsettings: "Database": { "UseMigrations": true }
```

## Producción

- Define `Jwt__Key` (variable de entorno o secretos), `ConnectionStrings__DefaultConnection` y `Seed__AdminPassword`.
- Deja `Seed:DatosDemo` en `false` y **cambia la contraseña del administrador**.
- En `frontend/src/app/pages/login.component.ts` pon `mostrarDemo = false` (quita los accesos rápidos).
- Compila el front con `npm run build` y sírvelo bajo el mismo dominio que la API (o ajusta `environment.apiUrl` y `Cors:Origins`).

## Subir a GitHub

```powershell
git init
git add .
git commit -m "feat: sistema de gestion operativa (API .NET 8 + Angular)"
git branch -M main
git remote add origin https://github.com/TU_USUARIO/gestion-operativa.git
git push -u origin main
```

Hay una pauta de commits sugerida en `docs/COMMITS.md`.
