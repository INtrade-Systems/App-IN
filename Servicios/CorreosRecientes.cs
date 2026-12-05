using System.IO;

namespace TrackIN.Servicios;

// Correos con los que se ha iniciado sesión en ESTA computadora (nunca contraseñas).
// Se guardan en %LocalAppData%\TrackIN\correos.txt, el más reciente primero.
public static class CorreosRecientes
{
    private const int Maximo = 8;
    private static readonly string Archivo =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrackIN", "correos.txt");

    public static List<string> Leer()
    {
        try
        {
            return File.Exists(Archivo)
                ? File.ReadAllLines(Archivo).Select(l => l.Trim()).Where(l => l.Contains('@')).Distinct(StringComparer.OrdinalIgnoreCase).Take(Maximo).ToList()
                : new();
        }
        catch { return new(); }
    }

    public static void Recordar(string correo) =>
        Guardar(Leer().Where(c => !c.Equals(correo, StringComparison.OrdinalIgnoreCase)).Prepend(correo.Trim().ToLowerInvariant()));

    public static void Olvidar(string correo) =>
        Guardar(Leer().Where(c => !c.Equals(correo, StringComparison.OrdinalIgnoreCase)));

    private static void Guardar(IEnumerable<string> correos)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Archivo)!);
            File.WriteAllLines(Archivo, correos.Take(Maximo));
        }
        catch { /* si no se puede guardar, solo no se recuerda */ }
    }
}
