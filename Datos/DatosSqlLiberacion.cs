using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace TrackIN.Datos;

// Liberación: cuando un documento cumple todos sus requerimientos pasa por revisión de control documental,
// autorización, publicación y difusión (tabla LIBERACION_DOCUMENTO). Cada paso guarda quién y cuándo.
// Al marcar "Publicación" el documento queda en estado Público; al desmarcarla regresa a En proceso.
public sealed partial class DatosSql
{
    public async Task<List<PasoLiberacion>> LiberacionesAsync()
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<PasoLiberacion>(@"
SELECT l.Codigo, l.Paso, l.Usuario, l.Fecha, l.Comentario, l.Motivo, u.Nombre AS NombreUsuario
FROM dbo.LIBERACION_DOCUMENTO l LEFT JOIN dbo.USUARIO u ON u.Usuario = l.Usuario
ORDER BY l.Codigo, l.Fecha;")).ToList();
    }

    // Solo marcan los responsables del paso (ver DatosSqlResponsables.cs). Un suplente debe dar el motivo.
    public Task MarcarPasoAsync(int codigo, string paso, string? comentario, string? motivo = null) => EnTransaccion(async (cn, tx) =>
    {
        var i = Array.IndexOf(LiberacionDoc.Pasos, paso);
        if (i < 0) throw new InvalidOperationException("Paso desconocido.");
        var suplente = await ExigirResponsableAsync(cn, tx, codigo, paso);
        motivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim();
        if (suplente && motivo is null) throw new InvalidOperationException("Marcas como suplente: escribe el motivo.");
        if (!suplente) motivo = null;
        var doc = await DocLiberacionAsync(cn, tx, codigo);
        if (doc.Total == 0 || doc.Hechos < doc.Total)
            throw new InvalidOperationException("El documento todavía tiene requerimientos pendientes.");
        if (doc.Estado == "Obsoleto") throw new InvalidOperationException("El documento está obsoleto.");
        var marcados = await PasosMarcadosAsync(cn, tx, codigo);
        if (marcados.Contains(paso)) return;
        if (i > 0 && !marcados.Contains(LiberacionDoc.Pasos[i - 1]))
            throw new InvalidOperationException($"Primero hay que marcar \"{LiberacionDoc.Pasos[i - 1]}\".");

        comentario = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();
        await cn.ExecuteAsync(@"
INSERT INTO dbo.LIBERACION_DOCUMENTO (Codigo, Paso, Usuario, Comentario, Motivo) VALUES (@codigo, @paso, @usuarioActual, @comentario, @motivo);",
            new { codigo, paso, usuarioActual, comentario = Corto(comentario, 500), motivo = Corto(motivo, 500) }, tx);
        var texto = "Marcado" + (motivo is null ? "" : $" como suplente · Motivo: {motivo}") + (comentario is null ? "" : $" · {comentario}");
        var cambios = new List<Cambio> { new("Liberación", null, paso, null, texto) };
        if (paso == LiberacionDoc.Publicacion && doc.Estado != "Público")
        {
            await cn.ExecuteAsync("UPDATE dbo.DOCUMENTO_MAESTRO SET Estado = N'Público' WHERE Codigo = @codigo;", new { codigo }, tx);
            cambios.Add(new Cambio("Cambió estado", null, "Estado", doc.Estado, "Público"));
        }
        await RegistrarAsync(cn, tx, codigo, doc.Nombre, cambios);
    });

    public Task DesmarcarPasoAsync(int codigo, string paso) => EnTransaccion(async (cn, tx) =>
    {
        await ExigirResponsableAsync(cn, tx, codigo, paso);
        var i = Array.IndexOf(LiberacionDoc.Pasos, paso);
        var marcados = await PasosMarcadosAsync(cn, tx, codigo);
        if (i < 0 || !marcados.Contains(paso)) return;
        var siguiente = LiberacionDoc.Pasos.Skip(i + 1).FirstOrDefault(marcados.Contains);
        if (siguiente is not null) throw new InvalidOperationException($"Primero hay que desmarcar \"{siguiente}\".");
        var doc = await DocLiberacionAsync(cn, tx, codigo);
        await cn.ExecuteAsync("DELETE FROM dbo.LIBERACION_DOCUMENTO WHERE Codigo = @codigo AND Paso = @paso;", new { codigo, paso }, tx);
        var cambios = new List<Cambio> { new("Liberación", null, paso, "Marcado", "Desmarcado") };
        if (paso == LiberacionDoc.Publicacion && doc.Estado == "Público")
        {
            await cn.ExecuteAsync("UPDATE dbo.DOCUMENTO_MAESTRO SET Estado = N'En proceso' WHERE Codigo = @codigo;", new { codigo }, tx);
            cambios.Add(new Cambio("Cambió estado", null, "Estado", "Público", "En proceso"));
        }
        await RegistrarAsync(cn, tx, codigo, doc.Nombre, cambios);
    });

    // En proceso / Editable las pone un Editor. Obsoleto (o sacarlo de Obsoleto) solo los responsables de
    // "Publicación" (titular o suplente); el rol, aunque sea Administrador, no basta. Público solo se pone marcando "Publicación".
    public Task CambiarEstadoAsync(int codigo, string estado) => EnTransaccion(async (cn, tx) =>
    {
        if (!LiberacionDoc.Estados.Contains(estado) || estado == "Público")
            throw new InvalidOperationException("Para publicar un documento hay que marcar el paso \"Publicación\".");
        var doc = await DocLiberacionAsync(cn, tx, codigo);
        if (doc.Estado == estado) return;
        if (estado == "Obsoleto" || doc.Estado == "Obsoleto")
            try { await ExigirResponsableAsync(cn, tx, codigo, LiberacionDoc.Publicacion); }
            catch (InvalidOperationException) { throw new InvalidOperationException("Marcar o quitar «Obsoleto» le toca a Control documental o al Director (suplente)."); }
        else
            await ExigirRolAsync(cn, tx, Rol.Editor);
        if (doc.Estado == "Público" && estado != "Obsoleto")
            throw new InvalidOperationException("Está publicado: para regresarlo, desmarca \"Publicación\" o márcalo como obsoleto.");
        await cn.ExecuteAsync("UPDATE dbo.DOCUMENTO_MAESTRO SET Estado = @estado WHERE Codigo = @codigo;", new { codigo, estado }, tx);
        await RegistrarAsync(cn, tx, codigo, doc.Nombre, new[] { new Cambio("Cambió estado", null, "Estado", doc.Estado, estado) });
    });

    private static async Task<(string Nombre, string Estado, int Total, int Hechos)> DocLiberacionAsync(SqlConnection cn, IDbTransaction tx, int codigo) =>
        await cn.QuerySingleOrDefaultAsync<(string, string, int, int)?>(@"
SELECT d.Documento_Maestro, d.Estado,
       (SELECT COUNT(*) FROM dbo.REQUERIMIENTO r WHERE r.Codigo_Maestro = d.Codigo),
       (SELECT COUNT(*) FROM dbo.REQUERIMIENTO r WHERE r.Codigo_Maestro = d.Codigo AND r.Realizado = 1)
FROM dbo.DOCUMENTO_MAESTRO d WHERE d.Codigo = @codigo;", new { codigo }, tx)
        ?? throw new InvalidOperationException($"No existe el documento {codigo}.");

    private static async Task<HashSet<string>> PasosMarcadosAsync(SqlConnection cn, IDbTransaction tx, int codigo) =>
        (await cn.QueryAsync<string>("SELECT Paso FROM dbo.LIBERACION_DOCUMENTO WHERE Codigo = @codigo;", new { codigo }, tx)).ToHashSet();

    // El rol se revisa en la base (no solo en pantalla).
    private static async Task ExigirRolAsync(SqlConnection cn, IDbTransaction tx, Rol minimo)
    {
        var rol = Roles.Leer(await cn.QuerySingleOrDefaultAsync<string?>(
            "SELECT Rol FROM dbo.USUARIO WHERE Usuario = @usuarioActual AND Activo = 1;", new { usuarioActual }, tx));
        if (rol < minimo) throw new InvalidOperationException($"Tu rol no permite este cambio (se necesita {Roles.Texto(minimo)}).");
    }
}
