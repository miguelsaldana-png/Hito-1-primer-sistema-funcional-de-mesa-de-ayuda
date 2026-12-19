# Diseño de la base de datos y justificación
estuiantes Miguel saldaña 4-829-484 Snyder Díaz 1-762-1088 
## Diagrama (entidad-relación)
```mermaid
erDiagram
    CATEGORIA ||--o{ TICKET : "clasifica"
    PRIORIDAD ||--o{ TICKET : "tiene"
    ESTADO    ||--o{ TICKET : "estado actual"
    TECNICO   |o--o{ TICKET : "es responsable de"
    TICKET    ||--o{ CAMBIO_ESTADO : "registra"
    TICKET    ||--o{ COMENTARIO : "recibe"
    ESTADO    ||--o{ CAMBIO_ESTADO : "estado anterior (opcional)"
    ESTADO    ||--o{ CAMBIO_ESTADO : "estado nuevo"
    CATEGORIA { int id PK  string nombre UK }
    PRIORIDAD { int id PK  string nombre  int orden }
    ESTADO { int id PK  string nombre  bool es_inicial  bool es_cierre  bool es_reapertura }
    TECNICO { int id PK  string nombre  string especialidad  bool activo }
    TICKET { int id PK  string titulo  text descripcion  int categoria_id FK  int prioridad_id FK  int estado_id FK  int tecnico_id FK  datetime fecha_creacion  datetime fecha_cierre }
    CAMBIO_ESTADO { int id PK  int ticket_id FK  int estado_anterior_id FK  int estado_nuevo_id FK  string motivo  datetime fecha_cambio }
    COMENTARIO { int id PK  int ticket_id FK  string texto  datetime fecha }
```
Cardinalidades: una categoría/prioridad/estado → muchos tickets; un técnico → 0..N tickets y un ticket → 0..1 técnico; un ticket → 0..N cambios y 0..N comentarios.

## Decisiones de diseño
1. **Categoría, prioridad, estado y técnico son tablas** y el ticket guarda solo su `id` (clave foránea). Cambiar el nombre de una categoría o técnico se hace en un solo registro y todas las consultas (JOIN) muestran el nombre nuevo.
2. **`tecnico.id` autoincremental**: dos técnicos con el mismo nombre se distinguen por id (ver datos de muestra: dos "Luis Gómez").
3. **`ticket.tecnico_id` nullable**: sin asignar = NULL; un único responsable actual.
4. **Desactivar técnicos con `activo`** en vez de borrarlos: conservan sus tickets. Todas las FK son `ON DELETE RESTRICT`, así la base impide dejar registros huérfanos.
5. **Historial en `cambio_estado`**: nunca se sobrescribe, solo se agregan filas. `ticket.estado_id` es el estado actual y siempre se actualiza en la misma **transacción** que inserta el cambio, por lo que coincide con el último cambio. El alta del ticket no es un cambio.
6. **Roles de estado como datos** (`es_inicial`, `es_cierre`, `es_reapertura`): el equipo decide qué estado es inicial, de cierre y de reapertura sin "quemar" nombres en el código. "Pendiente" = estado no de cierre.
7. **Cierres anteriores**: cada cierre/reapertura es una fila de `cambio_estado` (con su motivo = resolución y su fecha). `ticket.fecha_cierre` guarda solo el cierre **vigente** (NULL al reabrir).
8. **Comentarios** en tabla aparte, separados de los motivos de cambio; se muestran juntos en el seguimiento con `UNION ALL` ordenado por fecha y marcados por tipo.
9. **Restricciones CHECK**: texto no vacío (TRIM) y `fecha_cierre >= fecha_creacion`.

## Reportes
| | Reporte 1 — Carga por técnico | Reporte 2 — Pendientes por prioridad y antigüedad |
|---|---|---|
| Pregunta | ¿Cuántos tickets tiene cada técnico, cuántos pendientes/cerrados? | ¿Qué solicitudes siguen sin resolverse y cuáles atender primero? |
| Usuario | Responsable de la mesa de ayuda | Responsable de la mesa de ayuda |
| Decisión | Reasignar o asignar tickets sin responsable | Orden de atención; detectar tickets antiguos o sin responsable |
| Filtros | Categoría, fecha creación desde/hasta | Prioridad, categoría |
| Cálculos | `COUNT` total, `SUM(es_cierre=0)` pendientes, `SUM(es_cierre=1)` cerrados por técnico, total general | Cantidad y promedio de días abiertos por prioridad, total general; detalle ordenado por prioridad y antigüedad |

## Pruebas sugeridas con los datos de muestra
- Tras cargar el script: 44 tickets; 42 y 44 cerrados (2 concluidos), 42 pendientes.
- Reabrir #42 (responsable inactivo) → queda sin asignar con aviso. Reabrir #44 → conserva responsable.
- Cerrar un ticket sin responsable → rechazado. Intentar eliminar #41 → rechazado; eliminar un ticket "Solicitud de prueba" nuevo sin historial → permitido.
- Reporte 2 sin filtros → más de una página al imprimir. Filtrar una combinación sin tickets → mensaje "sin coincidencias".
