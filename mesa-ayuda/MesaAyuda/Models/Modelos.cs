namespace MesaAyuda.Models;

public record Resultado(bool Ok, string Mensaje, int? Id = null);

public class Categoria { public int Id { get; set; } public string Nombre { get; set; } = ""; }
public class Prioridad { public int Id { get; set; } public string Nombre { get; set; } = ""; }
public class Estado
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public bool EsInicial { get; set; }
    public bool EsCierre { get; set; }
    public bool EsReapertura { get; set; }
}
public class Tecnico
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Especialidad { get; set; } = "";
    public bool Activo { get; set; } = true;
    public int Asignados { get; set; }
}
public class TicketDatos
{
    public string Titulo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int CategoriaId { get; set; }
    public int PrioridadId { get; set; }
}
public class TicketInfo
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = "";
    public int PrioridadId { get; set; }
    public string Prioridad { get; set; } = "";
    public int EstadoId { get; set; }
    public string Estado { get; set; } = "";
    public bool EsCierre { get; set; }
    public int? TecnicoId { get; set; }
    public string? Tecnico { get; set; }
    public bool TecnicoActivo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaCierre { get; set; }
    public int DiasAbierto => (int)((FechaCierre ?? DateTime.Now) - FechaCreacion).TotalDays;
}
public class Evento
{
    public string Tipo { get; set; } = "";   // Comentario | Cambio de estado | Cierre | Reapertura
    public DateTime Fecha { get; set; }
    public string Texto { get; set; } = "";
    public string? Detalle { get; set; }
}
public class EstadoConteo { public string Nombre { get; set; } = ""; public bool EsCierre { get; set; } public int Cantidad { get; set; } }
public class FilaCarga { public string Tecnico { get; set; } = ""; public int Total { get; set; } public int Pendientes { get; set; } public int Cerrados { get; set; } }
