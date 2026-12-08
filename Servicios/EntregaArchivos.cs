using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.StaticFiles;
using TrackIN.Datos;

namespace TrackIN.Servicios;

// Entrega al navegador los archivos que están en el servidor (PDF, Word, evidencias...).
// Solo se abre con un enlace temporal que genera la app para quien ya inició sesión, y solo si el archivo
// está dentro de las carpetas permitidas (CarpetaDocumentos, CarpetaEvidencias, CarpetaArchivos y CarpetasPermitidas).
public sealed class EntregaArchivos(IDataProtectionProvider proteccion)
{
    private readonly ITimeLimitedDataProtector protector =
        proteccion.CreateProtector("TrackIN.Archivos").ToTimeLimitedDataProtector();
    private static readonly FileExtensionContentTypeProvider Tipos = new();

    // Carpeta donde se guardan los archivos que se suben desde la web.
    public static string CarpetaArchivos =>
        Configuracion.Valor("CarpetaArchivos") ?? Path.Combine(AppContext.BaseDirectory, "archivos");

    private static IEnumerable<string> Carpetas()
    {
        foreach (var clave in new[] { "CarpetaDocumentos", "CarpetaEvidencias" })
            if (Configuracion.Valor(clave) is { } c) yield return c;
        yield return CarpetaArchivos;
        foreach (var c in (Configuracion.Valor("CarpetasPermitidas") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            yield return c;
    }

    // Carpetas del NAS / servidor desde donde se puede elegir un archivo (sin la carpeta de archivos subidos).
    public static List<string> Raices()
    {
        var lista = new List<string>();
        foreach (var c in Carpetas().Where(c => !c.Equals(CarpetaArchivos, StringComparison.OrdinalIgnoreCase)))
            if (Directory.Exists(c) && !lista.Contains(c, StringComparer.OrdinalIgnoreCase)) lista.Add(c);
        return lista;
    }

    // Contenido de una carpeta, solo si está dentro de una raíz. Carpetas y archivos ordenados por nombre.
    public static (List<string> Carpetas, List<string> Archivos)? Listar(string carpeta)
    {
        var completa = Path.GetFullPath(carpeta).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var dentro = Raices().Any(r =>
        {
            var raiz = Path.GetFullPath(r).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return completa.Equals(raiz, StringComparison.OrdinalIgnoreCase)
                || completa.StartsWith(raiz + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        });
        if (!dentro || !Directory.Exists(completa)) return null;
        try
        {
            return (Directory.GetDirectories(completa).OrderBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase).ToList(),
                    Directory.GetFiles(completa).OrderBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase).ToList());
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { return null; }
    }

    public static bool Permitido(string ruta)
    {
        var archivo = Path.GetFullPath(ruta);
        return Carpetas().Any(c => archivo.StartsWith(Path.GetFullPath(c).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
    }

    // Enlace que dura 10 minutos. null si el archivo no existe o no está en una carpeta permitida.
    public string? Enlace(string ruta)
    {
        if (!File.Exists(ruta) || !Permitido(ruta)) return null;
        return "/archivo/" + Uri.EscapeDataString(protector.Protect(ruta, TimeSpan.FromMinutes(10)));
    }

    public IResult Servir(string token)
    {
        string ruta;
        try { ruta = protector.Unprotect(Uri.UnescapeDataString(token)); }
        catch { return Results.NotFound(); }
        if (!File.Exists(ruta) || !Permitido(ruta)) return Results.NotFound();

        var tipo = Tipos.TryGetContentType(ruta, out var t) ? t : "application/octet-stream";
        // PDF e imágenes se ven en el navegador; Word, Excel y demás se descargan.
        var enNavegador = tipo == "application/pdf" || tipo.StartsWith("image/");
        return enNavegador
            ? Results.File(ruta, tipo, enableRangeProcessing: true)
            : Results.File(ruta, tipo, Path.GetFileName(ruta));
    }
}
