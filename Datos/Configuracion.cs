using System.IO;
using System.Text.Json;

namespace TrackIN.Datos;

// Lee appsettings.json (junto a TrackIN.exe). La cadena de conexión NO está escrita en el código.
public static class Configuracion
{
    public const string Archivo = "appsettings.json";
    public static string Ruta => Path.Combine(AppContext.BaseDirectory, Archivo);

    // Dominio permitido para los correos (p. ej. "intradesystem.com"); null = cualquiera.
    public static string? DominioCorreo()
    {
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Ruta),
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            return json.RootElement.TryGetProperty("DominioCorreo", out var d) && d.GetString() is { Length: > 0 } s
                ? s.Trim().TrimStart('@').ToLowerInvariant() : null;
        }
        catch { return null; }
    }

    // Cualquier valor de texto de appsettings.json (null si no está o está vacío).
    public static string? Valor(string clave)
    {
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Ruta),
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            return json.RootElement.TryGetProperty(clave, out var v) && v.ValueKind == JsonValueKind.String
                   && !string.IsNullOrWhiteSpace(v.GetString()) ? v.GetString()!.Trim() : null;
        }
        catch { return null; }
    }

    // Días para hacer la difusión después de publicar: PlazoDifusionPorTipo ("Manual=14; Política=14")
    // si trae el tipo del documento; si no, PlazoDifusionDias; si tampoco, 7.
    public static int PlazoDifusion(string? tipo)
    {
        if (!string.IsNullOrWhiteSpace(tipo) && Valor("PlazoDifusionPorTipo") is { } porTipo)
            foreach (var par in porTipo.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var p = par.Split('=', 2, StringSplitOptions.TrimEntries);
                if (p.Length == 2 && string.Equals(p[0], tipo.Trim(), StringComparison.OrdinalIgnoreCase) && int.TryParse(p[1], out var d) && d > 0)
                    return d;
            }
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Ruta),
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (json.RootElement.TryGetProperty("PlazoDifusionDias", out var v)
                && (v.ValueKind == JsonValueKind.Number ? v.TryGetInt32(out var n) : int.TryParse(v.GetString(), out n)) && n > 0)
                return n;
        }
        catch { }
        return 7;
    }

    public static string CadenaConexion()
    {
        if (!File.Exists(Ruta))
            throw new InvalidOperationException($"No se encontró {Archivo} junto a TrackIN.exe ({Ruta}).");
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Ruta),
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var cadena = json.RootElement.GetProperty("ConnectionStrings").GetProperty("CatalogoMaestroISO").GetString();
            if (!string.IsNullOrWhiteSpace(cadena)) return cadena;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new InvalidOperationException($"{Archivo} no tiene el formato esperado: {ex.Message}", ex);
        }
        throw new InvalidOperationException($"{Archivo} no trae ConnectionStrings:CatalogoMaestroISO.");
    }
}
