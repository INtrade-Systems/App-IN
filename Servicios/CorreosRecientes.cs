using Microsoft.JSInterop;

namespace TrackIN.Servicios;

// Correos con los que se ha iniciado sesión en ESTE navegador (nunca contraseñas).
// Se guardan en el propio navegador (localStorage), el más reciente primero.
public sealed class CorreosRecientes(IJSRuntime js)
{
    private const int Maximo = 8;

    public async Task<List<string>> LeerAsync()
    {
        try
        {
            var texto = await js.InvokeAsync<string>("trackin.leerCorreos");
            return texto.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(l => l.Contains('@')).Distinct(StringComparer.OrdinalIgnoreCase).Take(Maximo).ToList();
        }
        catch { return new(); }
    }

    public async Task RecordarAsync(string correo) =>
        await GuardarAsync((await LeerAsync()).Where(c => !c.Equals(correo, StringComparison.OrdinalIgnoreCase)).Prepend(correo.Trim().ToLowerInvariant()));

    public async Task OlvidarAsync(string correo) =>
        await GuardarAsync((await LeerAsync()).Where(c => !c.Equals(correo, StringComparison.OrdinalIgnoreCase)));

    private async Task GuardarAsync(IEnumerable<string> correos)
    {
        try { await js.InvokeVoidAsync("trackin.guardarCorreos", string.Join(';', correos.Take(Maximo))); }
        catch { /* si no se puede guardar, solo no se recuerda */ }
    }
}
