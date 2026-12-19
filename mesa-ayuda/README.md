# Mesa de Ayuda — Proyecto final de Programación III
Estudiantes miguel saldaña 4-829-484 Snyder Díaz 1-762-1088 

Aplicación Blazor (.NET 10) con MySQL y ADO.NET (MySqlConnector) para gestionar solicitudes (tickets) de soporte.

## Requisitos
- .NET SDK 10
- MySQL 8.0.16 o superior (por las restricciones CHECK y las consultas recursivas de los datos de muestra)

## Configuración
1. Cree la base ejecutando, en este orden, los scripts de la carpeta `db/`:
   ```
   mysql -u root -p < db/01_crear_base.sql
   mysql -u root -p < db/02_datos_muestra.sql
   ```
   (`01` borra y recrea la base `mesa_ayuda`. `02` carga datos FICTICIOS.)
2. El repositorio **no contiene contraseñas**. Configure la cadena de conexión con *user-secrets*:
   ```
   cd MesaAyuda
   dotnet user-secrets set "ConnectionStrings:MesaAyuda" "Server=localhost;Port=3306;Database=mesa_ayuda;User ID=root;Password=SU_CLAVE;"
   ```
## Ejecución
```
cd MesaAyuda
dotnet run
```
Abra la URL que muestra la consola (por ejemplo `http://localhost:5000`).

## Funciones
- **Tickets**: registrar, listar, ver detalle, editar, eliminar (con confirmación), filtrar por estado, categoría y responsable, y contadores (total, pendientes, concluidos y por estado).
- **Categorías**: registrar, consultar y editar (sin eliminar).
- **Técnicos**: registrar, editar nombre/especialidad, activar/desactivar, ver sus tickets.
- **Seguimiento**: cambios de estado con motivo, historial cronológico, comentarios, cierre con resolución y reapertura.
- **Reportes** (vista + PDF con el botón "Obtener PDF (imprimir)" → *Guardar como PDF*):
  1. Carga de trabajo por técnico.
  2. Solicitudes pendientes por prioridad y antigüedad.

## Reglas de estados
| Estado | Rol |
|---|---|
| Nuevo | Inicial: todo ticket nace aquí (no cuenta como "cambio"). |
| En atención | Estado de **reapertura** (a él vuelve un ticket reabierto). |
| En espera | Intermedio. |
| Cerrado | **Cierre**: concluido. |

- Cada cambio guarda estado anterior, nuevo, fecha/hora automática y motivo obligatorio. Elegir el mismo estado no genera cambio.
- Para cerrar: el ticket debe tener responsable **activo**; el motivo es la resolución; la fecha de cierre es automática.
- Un ticket cerrado admite consulta, comentarios y reapertura. Para editarlo o reasignarlo hay que reabrirlo.
- Al reabrir se conserva el responsable si sigue activo; si está inactivo el ticket queda sin asignar y se avisa.
- No se elimina un ticket con cambios de estado o comentarios. Un técnico inactivo conserva sus tickets pero no recibe nuevos.
- Las reglas se validan en la interfaz **y** en los servicios (`Data/Servicios.cs`); los cambios de estado usan transacciones.

## Limitaciones conocidas
- No hay autenticación ni roles de usuario.
- No se pueden editar ni eliminar comentarios, ni eliminar categorías (según la consigna).
- El PDF se obtiene con la impresión del navegador.
- Cambiar los nombres de estados/roles requiere editar la tabla `estado`.

## Mejoras a partir de la retroalimentación anterior
(COMPLETAR: listar aquí las correcciones hechas tras el Hito 2.)

## Entrega
Todo en la rama `main`. Tag: `entrega-final`. Diseño y diagrama: `docs/DISENO.md`.
