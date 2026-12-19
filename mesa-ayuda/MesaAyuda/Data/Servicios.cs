using MesaAyuda.Models;
using MySqlConnector;

namespace MesaAyuda.Data;

public class CatalogoService(Db db)
{
    public Task<List<Estado>> EstadosAsync() => db.ListarAsync(
        "SELECT id, nombre, es_inicial, es_cierre, es_reapertura FROM estado ORDER BY id",
        r => new Estado { Id = r.I("id"), Nombre = r.S("nombre"), EsInicial = r.B("es_inicial"), EsCierre = r.B("es_cierre"), EsReapertura = r.B("es_reapertura") });

    public Task<List<Prioridad>> PrioridadesAsync() => db.ListarAsync(
        "SELECT id, nombre FROM prioridad ORDER BY orden",
        r => new Prioridad { Id = r.I("id"), Nombre = r.S("nombre") });
}

public class CategoriaService(Db db)
{
    public Task<List<Categoria>> ListarAsync() => db.ListarAsync(
        "SELECT id, nombre FROM categoria ORDER BY nombre",
        r => new Categoria { Id = r.I("id"), Nombre = r.S("nombre") });

    public async Task<Resultado> GuardarAsync(int id, string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return new(false, "El nombre de la categoría es obligatorio.");
        nombre = nombre.Trim();
        if (nombre.Length > 80) return new(false, "El nombre no puede superar 80 caracteres.");
        try
        {
            if (id == 0)
            {
                await db.EjecutarAsync("INSERT INTO categoria(nombre) VALUES(@n)", ("@n", nombre));
                return new(true, "Categoría registrada.");
            }
            var filas = await db.EjecutarAsync("UPDATE categoria SET nombre=@n WHERE id=@id", ("@n", nombre), ("@id", id));
            return filas > 0 ? new(true, "Categoría actualizada.") : new(false, "La categoría no existe.");
        }
        catch (MySqlException ex) when (ex.Number == 1062) { return new(false, "Ya existe una categoría con ese nombre."); }
        catch (MySqlException) { return new(false, "No se pudo guardar la categoría."); }
    }
}

public class TecnicoService(Db db)
{
    const string Sel = "SELECT t.id, t.nombre, t.especialidad, t.activo, (SELECT COUNT(*) FROM ticket x WHERE x.tecnico_id = t.id) AS asignados FROM tecnico t ";

    public Task<List<Tecnico>> ListarAsync(bool soloActivos = false) => db.ListarAsync(
        Sel + (soloActivos ? "WHERE t.activo = 1 " : "") + "ORDER BY t.nombre, t.id",
        r => new Tecnico { Id = r.I("id"), Nombre = r.S("nombre"), Especialidad = r.S("especialidad"), Activo = r.B("activo"), Asignados = r.I("asignados") });

    public async Task<Resultado> GuardarAsync(int id, string? nombre, string? especialidad)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return new(false, "El nombre del técnico es obligatorio.");
        if (string.IsNullOrWhiteSpace(especialidad)) return new(false, "La especialidad es obligatoria.");
        nombre = nombre.Trim(); especialidad = especialidad.Trim();
        if (nombre.Length > 100 || especialidad.Length > 100) return new(false, "Nombre y especialidad no pueden superar 100 caracteres.");
        try
        {
            if (id == 0)
            {
                await db.EjecutarAsync("INSERT INTO tecnico(nombre, especialidad, activo) VALUES(@n,@e,1)", ("@n", nombre), ("@e", especialidad));
                return new(true, "Técnico registrado (activo).");
            }
            var f = await db.EjecutarAsync("UPDATE tecnico SET nombre=@n, especialidad=@e WHERE id=@id", ("@n", nombre), ("@e", especialidad), ("@id", id));
            return f > 0 ? new(true, "Técnico actualizado.") : new(false, "El técnico no existe.");
        }
        catch (MySqlException) { return new(false, "No se pudo guardar el técnico."); }
    }

    public async Task<Resultado> CambiarActivoAsync(int id, bool activo)
    {
        try
        {
            var f = await db.EjecutarAsync("UPDATE tecnico SET activo=@a WHERE id=@id", ("@a", activo), ("@id", id));
            if (f == 0) return new(false, "El técnico no existe o ya tenía esa condición.");
            return new(true, activo ? "Técnico activado." : "Técnico desactivado: conserva sus tickets, pero no recibirá nuevas asignaciones.");
        }
        catch (MySqlException) { return new(false, "No se pudo cambiar la condición del técnico."); }
    }
}

public class TicketService(Db db)
{
    public const string Base = @"SELECT t.id, t.titulo, t.descripcion, t.categoria_id, c.nombre AS categoria,
        t.prioridad_id, p.nombre AS prioridad, t.estado_id, e.nombre AS estado, e.es_cierre,
        t.tecnico_id, te.nombre AS tecnico, te.activo AS tecnico_activo, t.fecha_creacion, t.fecha_cierre
        FROM ticket t JOIN categoria c ON c.id = t.categoria_id JOIN prioridad p ON p.id = t.prioridad_id
        JOIN estado e ON e.id = t.estado_id LEFT JOIN tecnico te ON te.id = t.tecnico_id ";

    public static TicketInfo Map(System.Data.Common.DbDataReader r) => new()
    {
        Id = r.I("id"), Titulo = r.S("titulo"), Descripcion = r.S("descripcion"),
        CategoriaId = r.I("categoria_id"), Categoria = r.S("categoria"),
        PrioridadId = r.I("prioridad_id"), Prioridad = r.S("prioridad"),
        EstadoId = r.I("estado_id"), Estado = r.S("estado"), EsCierre = r.B("es_cierre"),
        TecnicoId = r.NI("tecnico_id"), Tecnico = r.NS("tecnico"), TecnicoActivo = r.B("tecnico_activo"),
        FechaCreacion = r.D("fecha_creacion"), FechaCierre = r.ND("fecha_cierre")
    };

    /// tecnico: null = todos, 0 = sin asignar, otro = ese técnico.
    public Task<List<TicketInfo>> ListarAsync(int? estado, int? categoria, int? tecnico) => db.ListarAsync(
        Base + @"WHERE (@e IS NULL OR t.estado_id = @e) AND (@c IS NULL OR t.categoria_id = @c)
                 AND (@t IS NULL OR (@t = 0 AND t.tecnico_id IS NULL) OR t.tecnico_id = @t)
                 ORDER BY t.id DESC",
        Map, ("@e", estado), ("@c", categoria), ("@t", tecnico));

    public async Task<TicketInfo?> ObtenerAsync(int id)
        => (await db.ListarAsync(Base + "WHERE t.id = @id", Map, ("@id", id))).FirstOrDefault();

    public Task<List<EstadoConteo>> ConteosAsync() => db.ListarAsync(
        @"SELECT e.nombre, e.es_cierre, COUNT(t.id) AS n FROM estado e LEFT JOIN ticket t ON t.estado_id = e.id
          GROUP BY e.id, e.nombre, e.es_cierre ORDER BY e.id",
        r => new EstadoConteo { Nombre = r.S("nombre"), EsCierre = r.B("es_cierre"), Cantidad = r.I("n") });

    public Task<List<Evento>> HistorialAsync(int ticketId) => db.ListarAsync(
        @"SELECT CASE WHEN en.es_cierre = 1 THEN 'Cierre' WHEN ea.es_cierre = 1 THEN 'Reapertura' ELSE 'Cambio de estado' END AS tipo,
                 ce.fecha_cambio AS fecha, ce.motivo AS texto,
                 CONCAT(COALESCE(ea.nombre, '—'), ' → ', en.nombre) AS detalle
          FROM cambio_estado ce LEFT JOIN estado ea ON ea.id = ce.estado_anterior_id JOIN estado en ON en.id = ce.estado_nuevo_id
          WHERE ce.ticket_id = @id
          UNION ALL
          SELECT 'Comentario', fecha, texto, NULL FROM comentario WHERE ticket_id = @id
          ORDER BY fecha",
        r => new Evento { Tipo = r.S("tipo"), Fecha = r.D("fecha"), Texto = r.S("texto"), Detalle = r.NS("detalle") },
        ("@id", ticketId));

    static string? Validar(TicketDatos f)
    {
        if (string.IsNullOrWhiteSpace(f.Titulo)) return "El título es obligatorio.";
        if (f.Titulo.Trim().Length > 150) return "El título no puede superar 150 caracteres.";
        if (string.IsNullOrWhiteSpace(f.Descripcion)) return "La descripción es obligatoria.";
        if (f.CategoriaId <= 0) return "Seleccione una categoría.";
        if (f.PrioridadId <= 0) return "Seleccione una prioridad.";
        return null;
    }

    public async Task<Resultado> CrearAsync(TicketDatos f)
    {
        var err = Validar(f);
        if (err != null) return new(false, err);
        try
        {
            await using var c = await db.AbrirAsync();
            await using var cmd = Db.Cmd(c,
                @"INSERT INTO ticket(titulo, descripcion, categoria_id, prioridad_id, estado_id, fecha_creacion)
                  VALUES(@t, @d, @c, @p, (SELECT id FROM estado WHERE es_inicial = 1 LIMIT 1), @f)", null,
                ("@t", f.Titulo.Trim()), ("@d", f.Descripcion.Trim()), ("@c", f.CategoriaId), ("@p", f.PrioridadId), ("@f", DateTime.Now));
            await cmd.ExecuteNonQueryAsync();
            return new(true, "Ticket registrado.", (int)cmd.LastInsertedId);
        }
        catch (MySqlException ex) when (ex.Number == 1452) { return new(false, "La categoría o la prioridad seleccionada no es válida."); }
        catch (MySqlException) { return new(false, "No se pudo registrar el ticket."); }
    }

    public async Task<Resultado> ActualizarAsync(int id, TicketDatos f)
    {
        var err = Validar(f);
        if (err != null) return new(false, err);
        try
        {
            var t = await ObtenerAsync(id);
            if (t is null) return new(false, "El ticket no existe.");
            if (t.EsCierre) return new(false, "El ticket está cerrado. Debe reabrirlo antes de modificar sus datos.");
            await db.EjecutarAsync("UPDATE ticket SET titulo=@t, descripcion=@d, categoria_id=@c, prioridad_id=@p WHERE id=@id",
                ("@t", f.Titulo.Trim()), ("@d", f.Descripcion.Trim()), ("@c", f.CategoriaId), ("@p", f.PrioridadId), ("@id", id));
            return new(true, "Ticket actualizado.", id);
        }
        catch (MySqlException ex) when (ex.Number == 1452) { return new(false, "La categoría o la prioridad seleccionada no es válida."); }
        catch (MySqlException) { return new(false, "No se pudo actualizar el ticket."); }
    }

    public async Task<Resultado> AsignarAsync(int id, int? tecnicoId)
    {
        try
        {
            var t = await ObtenerAsync(id);
            if (t is null) return new(false, "El ticket no existe.");
            if (t.EsCierre) return new(false, "El ticket está cerrado. Debe reabrirlo antes de cambiar su responsable.");
            if (t.TecnicoId == tecnicoId) return new(false, "Ese ya es el responsable actual; no hubo cambios.");
            if (tecnicoId != null)
            {
                var tec = await db.ListarAsync("SELECT activo FROM tecnico WHERE id=@id", r => r.B("activo"), ("@id", tecnicoId));
                if (tec.Count == 0) return new(false, "El técnico seleccionado no existe.");
                if (!tec[0]) return new(false, "Un técnico inactivo no puede recibir nuevas asignaciones.");
            }
            await db.EjecutarAsync("UPDATE ticket SET tecnico_id=@t WHERE id=@id", ("@t", tecnicoId), ("@id", id));
            return new(true, tecnicoId == null ? "Se retiró el responsable; el ticket quedó sin asignar." : "Responsable asignado.");
        }
        catch (MySqlException) { return new(false, "No se pudo cambiar el responsable."); }
    }

    // ---------- cambios de estado (transaccionales) ----------
    record Bloqueado(int EstadoId, bool EsCierre, int? TecnicoId, bool TecnicoActivo, DateTime Creacion);

    static async Task<Bloqueado?> BloquearAsync(MySqlConnection c, MySqlTransaction tx, int id)
    {
        await using var cmd = Db.Cmd(c,
            @"SELECT t.estado_id, e.es_cierre, t.tecnico_id, te.activo, t.fecha_creacion
              FROM ticket t JOIN estado e ON e.id = t.estado_id LEFT JOIN tecnico te ON te.id = t.tecnico_id
              WHERE t.id = @id FOR UPDATE", tx, ("@id", id));
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        return new Bloqueado(r.I("estado_id"), r.B("es_cierre"), r.NI("tecnico_id"), r.B("activo"), r.D("fecha_creacion"));
    }

    static async Task<Estado?> EstadoAsync(MySqlConnection c, MySqlTransaction tx, int id)
    {
        await using var cmd = Db.Cmd(c, "SELECT id, nombre, es_inicial, es_cierre, es_reapertura FROM estado WHERE id=@id", tx, ("@id", id));
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        return new Estado { Id = r.I("id"), Nombre = r.S("nombre"), EsInicial = r.B("es_inicial"), EsCierre = r.B("es_cierre"), EsReapertura = r.B("es_reapertura") };
    }

    static async Task<int?> EstadoReaperturaAsync(MySqlConnection c, MySqlTransaction tx)
    {
        await using var cmd = Db.Cmd(c, "SELECT id FROM estado WHERE es_reapertura = 1 LIMIT 1", tx);
        var o = await cmd.ExecuteScalarAsync();
        return o is null ? null : Convert.ToInt32(o);
    }

    static async Task InsertarCambioAsync(MySqlConnection c, MySqlTransaction tx, int ticketId, int anterior, int nuevo, string motivo, DateTime fecha)
    {
        await using var cmd = Db.Cmd(c,
            "INSERT INTO cambio_estado(ticket_id, estado_anterior_id, estado_nuevo_id, motivo, fecha_cambio) VALUES(@t,@a,@n,@m,@f)", tx,
            ("@t", ticketId), ("@a", anterior), ("@n", nuevo), ("@m", motivo.Trim()), ("@f", fecha));
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<Resultado> CambiarEstadoAsync(int id, int nuevoId, string? motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo)) return new(false, "El motivo del cambio es obligatorio.");
        if (motivo.Trim().Length > 500) return new(false, "El motivo no puede superar 500 caracteres.");
        try
        {
            await using var c = await db.AbrirAsync();
            await using var tx = await c.BeginTransactionAsync();   // si algo falla o se retorna antes del Commit, se revierte todo
            var t = await BloquearAsync(c, tx, id);
            if (t is null) return new(false, "El ticket no existe.");
            if (t.EsCierre) return new(false, "El ticket está cerrado. Para continuar su atención use la acción 'Reabrir'.");
            if (t.EstadoId == nuevoId) return new(false, "El ticket ya está en ese estado; no se registró ningún cambio.");
            var nuevo = await EstadoAsync(c, tx, nuevoId);
            if (nuevo is null) return new(false, "El estado seleccionado no es válido.");

            var ahora = DateTime.Now;
            DateTime? cierre = null;
            if (nuevo.EsCierre)
            {
                if (t.TecnicoId is null || !t.TecnicoActivo)
                    return new(false, "Para cerrar el ticket debe tener un responsable activo. Asigne un técnico activo antes de cerrar.");
                if (ahora < t.Creacion) return new(false, "La fecha de cierre no puede ser anterior a la creación del ticket.");
                cierre = ahora;
            }
            await using (var up = Db.Cmd(c, "UPDATE ticket SET estado_id=@e, fecha_cierre=@f WHERE id=@id", tx, ("@e", nuevoId), ("@f", cierre), ("@id", id)))
                await up.ExecuteNonQueryAsync();
            await InsertarCambioAsync(c, tx, id, t.EstadoId, nuevoId, motivo, ahora);
            await tx.CommitAsync();
            return new(true, nuevo.EsCierre ? "Ticket cerrado; el motivo quedó registrado como resolución." : "Estado actualizado.");
        }
        catch (MySqlException) { return new(false, "No se pudo completar la operación. No se realizó ningún cambio."); }
    }

    public async Task<Resultado> ReabrirAsync(int id, string? motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo)) return new(false, "El motivo de la reapertura es obligatorio.");
        if (motivo.Trim().Length > 500) return new(false, "El motivo no puede superar 500 caracteres.");
        try
        {
            await using var c = await db.AbrirAsync();
            await using var tx = await c.BeginTransactionAsync();
            var t = await BloquearAsync(c, tx, id);
            if (t is null) return new(false, "El ticket no existe.");
            if (!t.EsCierre) return new(false, "Solo se puede reabrir un ticket cerrado.");
            var destino = await EstadoReaperturaAsync(c, tx);
            if (destino is null) return new(false, "No hay un estado de reapertura configurado.");

            bool pierdeResponsable = t.TecnicoId != null && !t.TecnicoActivo;
            int? nuevoTecnico = pierdeResponsable ? null : t.TecnicoId;
            await using (var up = Db.Cmd(c, "UPDATE ticket SET estado_id=@e, fecha_cierre=NULL, tecnico_id=@t WHERE id=@id", tx,
                ("@e", destino), ("@t", nuevoTecnico), ("@id", id)))
                await up.ExecuteNonQueryAsync();
            await InsertarCambioAsync(c, tx, id, t.EstadoId, destino.Value, motivo, DateTime.Now);
            await tx.CommitAsync();
            return new(true, pierdeResponsable
                ? "Ticket reabierto. Su responsable anterior está inactivo, por lo que el ticket quedó SIN ASIGNAR."
                : "Ticket reabierto.");
        }
        catch (MySqlException) { return new(false, "No se pudo reabrir el ticket. No se realizó ningún cambio."); }
    }

    public async Task<Resultado> ComentarAsync(int id, string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return new(false, "El comentario no puede estar vacío.");
        if (texto.Trim().Length > 1000) return new(false, "El comentario no puede superar 1000 caracteres.");
        try
        {
            await db.EjecutarAsync("INSERT INTO comentario(ticket_id, texto, fecha) VALUES(@t,@x,@f)",
                ("@t", id), ("@x", texto.Trim()), ("@f", DateTime.Now));
            return new(true, "Comentario registrado.");
        }
        catch (MySqlException ex) when (ex.Number == 1452) { return new(false, "El ticket no existe."); }
        catch (MySqlException) { return new(false, "No se pudo guardar el comentario."); }
    }

    public async Task<Resultado> EliminarAsync(int id)
    {
        try
        {
            await using var c = await db.AbrirAsync();
            await using var tx = await c.BeginTransactionAsync();
            if (await BloquearAsync(c, tx, id) is null) return new(false, "El ticket no existe.");
            await using var q = Db.Cmd(c,
                "SELECT (SELECT COUNT(*) FROM cambio_estado WHERE ticket_id=@id) + (SELECT COUNT(*) FROM comentario WHERE ticket_id=@id)", tx, ("@id", id));
            var n = Convert.ToInt32(await q.ExecuteScalarAsync());
            if (n > 0) return new(false, "El ticket no se puede eliminar: tiene cambios de estado o comentarios y se conserva para mantener su seguimiento.");
            await using var del = Db.Cmd(c, "DELETE FROM ticket WHERE id=@id", tx, ("@id", id));
            await del.ExecuteNonQueryAsync();
            await tx.CommitAsync();
            return new(true, "Ticket eliminado.");
        }
        catch (MySqlException) { return new(false, "No se pudo eliminar el ticket."); }
    }
}

public class ReporteService(Db db)
{
    /// Reporte 1: carga de trabajo por técnico (resumen). Filtros: categoría y rango de fechas de creación.
    public Task<List<FilaCarga>> CargaAsync(int? categoria, DateTime? desde, DateTime? hasta) => db.ListarAsync(
        @"SELECT COALESCE(te.nombre, 'Sin asignar') AS tecnico, COUNT(*) AS total,
                 SUM(e.es_cierre = 0) AS pendientes, SUM(e.es_cierre = 1) AS cerrados
          FROM ticket t JOIN estado e ON e.id = t.estado_id LEFT JOIN tecnico te ON te.id = t.tecnico_id
          WHERE (@c IS NULL OR t.categoria_id = @c) AND (@d IS NULL OR t.fecha_creacion >= @d) AND (@h IS NULL OR t.fecha_creacion < @h)
          GROUP BY t.tecnico_id, te.nombre ORDER BY pendientes DESC, tecnico",
        r => new FilaCarga { Tecnico = r.S("tecnico"), Total = r.I("total"), Pendientes = r.I("pendientes"), Cerrados = r.I("cerrados") },
        ("@c", categoria), ("@d", desde?.Date), ("@h", hasta?.Date.AddDays(1)));

    /// Reporte 2: tickets pendientes ordenados por prioridad y antigüedad. Filtros: prioridad y categoría.
    public Task<List<TicketInfo>> PendientesAsync(int? prioridad, int? categoria) => db.ListarAsync(
        TicketService.Base + @"WHERE e.es_cierre = 0 AND (@p IS NULL OR t.prioridad_id = @p) AND (@c IS NULL OR t.categoria_id = @c)
                               ORDER BY p.orden, t.fecha_creacion",
        TicketService.Map, ("@p", prioridad), ("@c", categoria));
}
