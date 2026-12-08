using System.IO;
using Dapper;

namespace TrackIN.Datos;

// Evidencias de la difusión (tabla EVIDENCIA_DIFUSION): fotografías, lista de asistencia, presentación u otros.
// El archivo elegido se COPIA a la carpeta CarpetaEvidencias de appsettings.json (el original no se mueve)
// y en la base solo se guarda la ruta de la copia.
// Suben: el autor del documento y los suplentes de Difusión (el rol, aunque sea Administrador, no basta).
// Quitan: quien la subió, el autor o un suplente (la copia se queda en la carpeta; solo sale de la lista).
public sealed partial class DatosSql
{
    public async Task<List<EvidenciaDifusion>> EvidenciasAsync()
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<EvidenciaDifusion>(@"
SELECT e.ID_Evidencia AS Id, e.Codigo, e.Tipo, e.Archivo, e.Nombre_Original AS NombreOriginal, e.Usuario, e.Fecha, u.Nombre AS NombreUsuario
FROM dbo.EVIDENCIA_DIFUSION e LEFT JOIN dbo.USUARIO u ON u.Usuario = e.Usuario
ORDER BY e.Codigo, e.Fecha;")).ToList();
    }

    public async Task AgregarEvidenciaAsync(int codigo, string tipo, string archivoOrigen)
    {
        if (!EvidenciaDifusion.Tipos.Contains(tipo)) throw new InvalidOperationException("Elige el tipo de evidencia.");
        var origen = Uri.TryCreate(archivoOrigen, UriKind.Absolute, out var u) && u.IsFile ? u.LocalPath : archivoOrigen;
        if (!File.Exists(origen)) throw new InvalidOperationException("No se encontró el archivo que elegiste.");
        var carpeta = Configuracion.Valor("CarpetaEvidencias")
            ?? throw new InvalidOperationException("Falta configurar la carpeta de evidencias (CarpetaEvidencias en appsettings.json).");

        string? copia = null;
        try
        {
            await EnTransaccion(async (cn, tx) =>
            {
                var doc = await DocLiberacionAsync(cn, tx, codigo);
                var marcados = await PasosMarcadosAsync(cn, tx, codigo);
                if (!marcados.Contains(LiberacionDoc.Publicacion))
                    throw new InvalidOperationException("Las evidencias de la difusión se agregan cuando el documento ya está publicado.");
                // Solo quien hace la difusión: el autor o un suplente asignado (el rol, aunque sea Administrador, no basta).
                await ExigirResponsableAsync(cn, tx, codigo, LiberacionDoc.Difusion);

                Directory.CreateDirectory(carpeta);
                var nombre = Path.GetFileName(origen);
                copia = Path.Combine(carpeta, Limpio($"{codigo} - {tipo} - {DateTime.Now:yyyyMMdd-HHmmss} - {nombre}"));
                File.Copy(origen, copia, overwrite: false);

                await cn.ExecuteAsync(@"
INSERT INTO dbo.EVIDENCIA_DIFUSION (Codigo, Tipo, Archivo, Nombre_Original, Usuario) VALUES (@codigo, @tipo, @archivo, @nombre, @usuarioActual);",
                    new { codigo, tipo, archivo = new Uri(copia).AbsoluteUri, nombre = Corto(nombre, 260), usuarioActual }, tx);
                await RegistrarAsync(cn, tx, codigo, doc.Nombre, new[] { new Cambio("Agregó evidencia", null, "Difusión", null, $"{tipo} · {nombre}") });
            });
        }
        catch
        {
            if (copia is not null && File.Exists(copia)) { try { File.Delete(copia); } catch { } }   // no dejar copias sin registro
            throw;
        }
    }

    public Task QuitarEvidenciaAsync(int id) => EnTransaccion(async (cn, tx) =>
    {
        var e = await cn.QuerySingleOrDefaultAsync<(int Codigo, string Tipo, string Nombre, string Usuario)?>(
            "SELECT Codigo, Tipo, Nombre_Original, Usuario FROM dbo.EVIDENCIA_DIFUSION WHERE ID_Evidencia = @id;", new { id }, tx);
        if (e is not { } x) return;
        // La quita quien la subió o quien hace la difusión de ese documento (autor o suplente); el rol no basta.
        if (!string.Equals(x.Usuario, usuarioActual, StringComparison.OrdinalIgnoreCase))
            await ExigirResponsableAsync(cn, tx, x.Codigo, LiberacionDoc.Difusion);
        var doc = await DocLiberacionAsync(cn, tx, x.Codigo);
        await cn.ExecuteAsync("DELETE FROM dbo.EVIDENCIA_DIFUSION WHERE ID_Evidencia = @id;", new { id }, tx);
        await RegistrarAsync(cn, tx, x.Codigo, doc.Nombre, new[] { new Cambio("Quitó evidencia", null, "Difusión", $"{x.Tipo} · {x.Nombre}", null) });
    });

    // Quita del nombre del archivo los caracteres que Windows no acepta.
    private static string Limpio(string nombre) =>
        string.Concat(nombre.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
}
