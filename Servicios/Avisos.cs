namespace TrackIN.Servicios;

// Mensajes cortos que aparecen en la esquina: se ven 3 segundos y luego se desvanecen poco a poco.
public sealed class Avisos
{
    public sealed record Aviso(int Id, string Texto, string Tipo);

    public const int MsVisible = 3000;      // tiempo completo en pantalla
    public const int MsDesvanecer = 1200;   // lo que tarda en desaparecer (lo mismo que la animación en app.css)

    private int siguiente;
    private readonly List<Aviso> lista = new();

    public IReadOnlyList<Aviso> Lista => lista;
    public event Action? Cambio;

    public void Error(string texto) => Mostrar(texto, "error");
    public void Exito(string texto) => Mostrar(texto, "exito");
    public void Info(string texto) => Mostrar(texto, "info");

    private void Mostrar(string texto, string tipo)
    {
        var aviso = new Aviso(++siguiente, texto, tipo);
        lista.Add(aviso);
        Cambio?.Invoke();
        _ = QuitarDespues(aviso);
    }

    public void Quitar(Aviso aviso)
    {
        if (lista.Remove(aviso)) Cambio?.Invoke();
    }

    private async Task QuitarDespues(Aviso aviso)
    {
        await Task.Delay(MsVisible + MsDesvanecer);
        Quitar(aviso);
    }
}
