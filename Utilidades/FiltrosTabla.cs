namespace TrackIN.Utilidades;

// Guarda los filtros y el orden de una tabla, como el autofiltro de Excel.
// Cada pantalla dice qué columnas tiene; este objeto filtra y ordena las filas.
public sealed class FiltrosTabla<T>
{
    private readonly Dictionary<string, Func<T, string>> columnas = new();

    // Columna -> valores marcados. Si una columna no está aquí, se muestran todos sus valores.
    public Dictionary<string, HashSet<string>> Seleccion { get; } = new();
    public string? OrdenColumna { get; set; }
    public bool OrdenAscendente { get; set; } = true;

    public FiltrosTabla<T> Columna(string clave, Func<T, string?> valor)
    {
        columnas[clave] = fila => (valor(fila) ?? "").Trim();
        return this;
    }

    public string Valor(T fila, string clave) => columnas[clave](fila);

    public List<string> ValoresDistintos(IEnumerable<T> filas, string clave) =>
        filas.Select(columnas[clave]).Distinct().OrderBy(v => v, ComparadorNatural.Instancia).ToList();

    public bool Activo(string clave) => Seleccion.ContainsKey(clave) || OrdenColumna == clave;

    public bool HayFiltros => Seleccion.Count > 0;

    public void QuitarTodo()
    {
        Seleccion.Clear();
        OrdenColumna = null;
    }

    public IEnumerable<T> Aplicar(IEnumerable<T> filas)
    {
        foreach (var (clave, marcados) in Seleccion)
        {
            var obtener = columnas[clave];
            filas = filas.Where(f => marcados.Contains(obtener(f)));
        }
        if (OrdenColumna is not null && columnas.TryGetValue(OrdenColumna, out var ordenar))
        {
            filas = OrdenAscendente
                ? filas.OrderBy(ordenar, ComparadorNatural.Instancia)
                : filas.OrderByDescending(ordenar, ComparadorNatural.Instancia);
        }
        return filas;
    }
}

// Ordena números como números (2 antes que 10) y el resto como texto.
public sealed class ComparadorNatural : IComparer<string>
{
    public static readonly ComparadorNatural Instancia = new();

    public int Compare(string? a, string? b)
    {
        a ??= ""; b ??= "";
        if (decimal.TryParse(a, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var na) &&
            decimal.TryParse(b, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var nb))
            return na.CompareTo(nb);
        return string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase);
    }
}
