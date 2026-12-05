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
