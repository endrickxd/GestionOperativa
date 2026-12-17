# Endpoints principales

Todos requieren `Authorization: Bearer <token>` salvo el login.

| Método | Ruta | Roles |
|---|---|---|
| POST | /api/auth/login | público |
| GET | /api/auth/me · POST /api/auth/cambiar-password | todos |
| GET/POST/PUT/DELETE | /api/productos | lectura todos · escritura Admin/Operador · baja Admin |
| GET/POST/PUT/DELETE | /api/clientes | igual que productos |
| POST | /api/inventario/entrada · /salida | Admin, Operador |
| POST | /api/inventario/ajuste | Admin |
| GET | /api/inventario/movimientos · /alertas | todos |
| GET | /api/inventario/movimientos/csv | Admin, Auditor |
| GET/POST | /api/facturas · GET /api/facturas/{id}/pdf | lectura todos · crear Admin/Operador |
| POST | /api/facturas/{id}/anular | Admin |
| GET | /api/reportes/dashboard | todos |
| GET | /api/reportes/ventas · /ventas/csv · /stock-valorizado · /top-productos | Admin, Auditor |
| GET/POST/PUT | /api/usuarios (+ /estado, /password) | Admin |

Swagger: http://localhost:5065/swagger (botón **Authorize**, pega solo el token).
