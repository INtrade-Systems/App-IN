using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace TrackIN.Servicios;

// Abre en el navegador los archivos que guarda el servidor (el PDF de la norma o del documento, en la página exacta)
// y recibe los archivos que la gente sube.
public sealed class BuscadorArchivos(EntregaArchivos entrega, IJSRuntime js, Sesion sesion, Avisos avisos)
{
    public const long MaximoBytes = 50 * 1024 * 1024;

    // Abre un archivo guardado en la base ("file:///...") en una pestaña nueva, en la página indicada si es PDF.
    // Regresa false si no existe en el servidor (para que la pantalla avise).
    public async Task<bool> AbrirPdf(string? ruta, int? pagina)
    {
        if (!sesion.Iniciada || string.IsNullOrWhiteSpace(ruta)) return false;
        var local = Uri.TryCreate(ruta, UriKind.Absolute, out var uri) && uri.IsFile ? uri.LocalPath : ruta;
        var enlace = entrega.Enlace(local);
        if (enlace is null) return false;

        // Word, Excel y PowerPoint en una ruta de red (NAS): se abren en el Office de la computadora de quien da el clic,
        // como al abrir un adjunto de Outlook. Office abre y guarda directo en el NAS con los permisos de esa persona.
        if (local.StartsWith(@"\\") && EsquemaOffice(Path.GetExtension(local)) is { } esquema)
        {
            await js.InvokeVoidAsync("trackin.irA", $"{esquema}:ofe|u|{local.Replace(" ", "%20")}");
            return true;
        }
        if (pagina is > 0 && Path.GetExtension(local).Equals(".pdf", StringComparison.OrdinalIgnoreCase)) enlace += $"#page={pagina}";
        await js.InvokeVoidAsync("trackin.abrir", enlace);
        return true;
    }

    // Programa de Office que abre cada tipo de archivo (null = no es de Office: se ve o se descarga en el navegador).
    private static string? EsquemaOffice(string extension) => extension.ToLowerInvariant() switch
    {
        ".doc" or ".docx" or ".docm" or ".dot" or ".dotx" => "ms-word",
        ".xls" or ".xlsx" or ".xlsm" or ".csv" => "ms-excel",
        ".ppt" or ".pptx" or ".pptm" => "ms-powerpoint",
        _ => null,
    };

    // Cuando la norma no tiene archivo: antes se abría el buscador de Windows; ahora solo se avisa.
    public Task Abrir(string? clausula)
    {
        avisos.Error(string.IsNullOrWhiteSpace(clausula)
            ? "No se encontró el archivo de la norma."
            : $"No se encontró el archivo de la norma para la cláusula {clausula}.");
        return Task.CompletedTask;
    }

    // Guarda en el servidor el archivo que la persona eligió en su computadora y regresa su ruta ("file:///...").
    public async Task<string> Subir(IBrowserFile archivo, string subcarpeta)
    {
        var nombre = string.Concat(Path.GetFileName(archivo.Name).Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        // Cada archivo va en su propia carpeta con la fecha, para que dos con el mismo nombre no se pisen.
        var carpeta = Path.Combine(EntregaArchivos.CarpetaArchivos, subcarpeta, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(carpeta);
        var destino = Path.Combine(carpeta, nombre);
        await using (var salida = File.Create(destino))
            await archivo.OpenReadStream(MaximoBytes).CopyToAsync(salida);
        return new Uri(destino).AbsoluteUri;
    }

}
