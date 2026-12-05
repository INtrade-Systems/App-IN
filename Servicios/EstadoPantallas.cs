namespace TrackIN.Servicios;

// Recuerda cómo dejaste cada pantalla (búsqueda, filtros, orden) mientras la app está abierta,
// para que al REGRESAR la encuentres igual y sigas donde ibas.
public sealed class EstadoPantallas
{
    private readonly Dictionary<string, object> datos = new();

    public T Obtener<T>(string clave, Func<T> crear) where T : class
    {
        if (!datos.TryGetValue(clave, out var valor))
            datos[clave] = valor = crear();
        return (T)valor;
    }
}

// Lo que se recuerda de una tabla además de sus filtros de columna.
public sealed class Busqueda
{
    public string Texto { get; set; } = "";
    public bool Panel { get; set; }   // un panel abierto (archivados, etc.)
    public string Vista { get; set; } = "";
    public string Documento { get; set; } = "";               // documento elegido en el buscador ("" = todos)
    public HashSet<int> Abiertos { get; } = new();            // grupos desplegados   // vista rápida elegida (p. ej. "sin empezar")
}
