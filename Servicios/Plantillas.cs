using System.IO;
using TrackIN.Datos;

namespace TrackIN.Servicios;

// Nuevos documentos desde la plantilla oficial (rutas en appsettings.json: PlantillaDocumento y CarpetaDocumentos).
public static class Plantillas
{
    public static bool Configurada =>
        Configuracion.Valor("PlantillaDocumento") is not null && Configuracion.Valor("CarpetaDocumentos") is not null;

    // Regresa la ruta del archivo creado. Si ya existe uno con ese nombre, no lo sobrescribe: lo usa.
    public static string Crear(int codigo, string nombre)
    {
        var plantilla = Configuracion.Valor("PlantillaDocumento") ?? throw new InvalidOperationException("No hay plantilla configurada.");
        var carpeta = Configuracion.Valor("CarpetaDocumentos") ?? throw new InvalidOperationException("No hay carpeta configurada.");
        if (!File.Exists(plantilla)) throw new InvalidOperationException($"No se encontró la plantilla: {plantilla}");
        if (string.IsNullOrWhiteSpace(nombre)) throw new InvalidOperationException("Escribe primero el nombre del documento.");

        var limpio = string.Concat(nombre.Trim().Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c));
        Directory.CreateDirectory(carpeta);
        var destino = Path.Combine(carpeta, $"{codigo} - {limpio}{Path.GetExtension(plantilla)}");
        if (!File.Exists(destino)) File.Copy(plantilla, destino);
        return destino;
    }
}
