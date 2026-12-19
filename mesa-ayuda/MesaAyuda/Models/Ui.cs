namespace MesaAyuda.Models;

/// Clases CSS según el estado y la prioridad (solo presentación).
public static class Ui
{
    public static string Estado(string n) => n switch
    {
        "Nuevo" => "pill-nuevo", "En atención" => "pill-atencion", "En espera" => "pill-espera", "Cerrado" => "pill-cerrado", _ => "pill-otro"
    };
    public static string Prioridad(string n) => n switch { "Alta" => "dot-alta", "Media" => "dot-media", "Baja" => "dot-baja", _ => "" };
}
