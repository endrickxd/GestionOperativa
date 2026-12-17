# Gestión Operativa

Sistema web de **facturación e inventario** con acceso por roles. Permite llevar el control de productos e insumos, emitir facturas con recibo en PDF, vigilar el stock con alertas de mínimo y consultar reportes de ventas, todo desde una interfaz moderna con tema claro y oscuro.

Es una aplicación pensada para pequeños y medianos negocios que necesitan ordenar su operación diaria: saber qué hay en inventario, qué se vendió, a quién y cuánto.

## ¿Qué hace?

- **Productos e insumos:** catálogo con precio, unidad y stock mínimo.
- **Inventario:** entradas, salidas y ajustes, con historial completo de movimientos y alertas cuando el stock baja del mínimo.
- **Facturación:** facturas con IVA, descuento automático de stock, recibo en PDF y anulación con motivo (el stock se devuelve).
- **Clientes:** directorio con búsqueda y paginación.
- **Reportes:** dashboard con ventas, productos más vendidos, stock valorizado y exportación a CSV.
- **Usuarios y seguridad:** inicio de sesión con JWT, roles y validaciones en el front y en el servidor.

## Roles y permisos

| Rol | Qué puede hacer |
|---|---|
| **Administrador** | Todo: gestionar usuarios, productos y clientes, registrar entradas, salidas y ajustes de inventario, emitir y anular facturas, ver reportes y exportar CSV. |
| **Operador** | Trabajo diario: crear y editar productos y clientes, registrar entradas y salidas de inventario y emitir facturas. No puede anular facturas, hacer ajustes, ver reportes ni gestionar usuarios. |
| **Auditor** | Solo lectura y control: consulta productos, clientes, facturas e inventario, ve los reportes y exporta CSV. No puede crear ni modificar nada. |

## Stack tecnológico

| Capa | Tecnologías |
|---|---|
| **Frontend** | ![Angular](https://img.shields.io/badge/Angular_19-DD0031?logo=angular&logoColor=white) ![TypeScript](https://img.shields.io/badge/TypeScript-3178C6?logo=typescript&logoColor=white) ![RxJS](https://img.shields.io/badge/RxJS-B7178C?logo=reactivex&logoColor=white) ![CSS3](https://img.shields.io/badge/CSS3-1572B6?logo=css3&logoColor=white) |
| **Backend** | ![.NET 8](https://img.shields.io/badge/.NET_8-512BD4?logo=dotnet&logoColor=white) ![C#](https://img.shields.io/badge/C%23-512BD4?logo=csharp&logoColor=white) ![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-5C2D91?logo=dotnet&logoColor=white) |
| **Base de datos** | ![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?logo=microsoftsqlserver&logoColor=white) ![EF Core](https://img.shields.io/badge/EF_Core_8-512BD4?logo=dotnet&logoColor=white) |
| **Seguridad** | ![JWT](https://img.shields.io/badge/JWT-000000?logo=jsonwebtokens&logoColor=white) ![BCrypt](https://img.shields.io/badge/BCrypt-338?logo=letsencrypt&logoColor=white) |
| **Validación** | ![FluentValidation](https://img.shields.io/badge/FluentValidation-512BD4?logo=dotnet&logoColor=white) |
| **Documentos** | ![QuestPDF](https://img.shields.io/badge/QuestPDF-E2574C?logo=adobeacrobatreader&logoColor=white) |
| **Pruebas** | ![xUnit](https://img.shields.io/badge/xUnit-5C2D91?logo=dotnet&logoColor=white) |
| **Herramientas** | ![Swagger](https://img.shields.io/badge/Swagger-85EA2D?logo=swagger&logoColor=black) ![GitHub Actions](https://img.shields.io/badge/GitHub_Actions-2088FF?logo=githubactions&logoColor=white) ![Git](https://img.shields.io/badge/Git-F05032?logo=git&logoColor=white) |
## Estructura

```
src/
  GestionOperativa.Domain          Entidades y reglas de negocio
  GestionOperativa.Application     Casos de uso, DTOs y validaciones
  GestionOperativa.Infrastructure  Base de datos, JWT, PDF y datos de ejemplo
  GestionOperativa.Api             Controladores y configuración de la API
tests/                             Pruebas unitarias
frontend/                          Aplicación Angular
```

## Cómo ejecutarlo

Requisitos: .NET SDK 8, Node.js 20 o 22 y SQL Server (Express o LocalDB).

### Usuarios de demostración

| Rol | Correo | Contraseña |
|---|---|---|
| Administrador | `admin@gestion.com` | `Admin123*` |
| Operador | `operador@gestion.com` | `Operador123*` |
| Auditor | `auditor@gestion.com` | `Auditor123*` |

> Solo para entorno local. En producción cambia las contraseñas, define tu propia clave JWT y desactiva los datos de ejemplo.

## Autor

**Xavier Matos** · [GitHub](https://github.com/endrickxd) · [Portafolio](https://endricdev.netlify.app)
