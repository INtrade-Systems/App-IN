using System.Data;
using System.Globalization;
using Dapper;
using Microsoft.Data.SqlClient;

namespace TrackIN.Datos;

// Bitácora de cambios: cada vez que la app guarda algo, en la MISMA transacción se anota
// quién (usuario de Windows), cuándo, qué documento/requerimiento, qué dato y su valor antes y después.
// Si el guardado falla, la anotación también se deshace: no hay cambios sin registro ni registros sin cambio.
public sealed partial class DatosSql
{
    private sealed record Cambio(string Accion, string? Requerimiento = null, string? Campo = null,
                                 string? Antes = null, string? Despues = null);

    // La app muestra la bitácora a partir de CONFIGURACION_APP 'BitacoraDesde' (fecha y hora ISO, p. ej. 2026-12-07T15:30:00).
    // Lo anterior (pruebas) sigue guardado en la base, solo no se muestra. Sin esa clave se muestra todo.
    private const string DesdeSql =
        "Fecha >= ISNULL((SELECT TRY_CONVERT(datetime2, Valor, 126) FROM dbo.CONFIGURACION_APP WHERE Clave = N'BitacoraDesde'), '19000101')";

    // ---------------- Escribir en la bitácora ----------------

    private static async Task RegistrarAsync(SqlConnection cn, IDbTransaction tx, int? codigo, string? documento,
                                             IEnumerable<Cambio> cambios, string? usuario = null)
    {
        // Codigo_Documento e ID_Requerimiento son llaves foráneas: solo se enlazan si el documento o el
        // requerimiento existen. Si ya no existe (p. ej. "Quitó requerimiento"), el enlace queda vacío
        // y el ID se escribe al inicio del valor anterior para que no se pierda.
        // "usuario" solo se usa en el registro y la confirmación, cuando todavía no hay sesión iniciada.
        usuario ??= usuarioActual;
        if (usuario is null) throw new InvalidOperationException("Inicia sesión para guardar cambios.");
        foreach (var c in cambios)
            await cn.ExecuteAsync(@"
INSERT INTO dbo.BITACORA_CAMBIOS (Usuario, Accion, Codigo_Documento, Documento, ID_Requerimiento, Campo, Valor_Anterior, Valor_Nuevo)
VALUES (@usuario, @Accion,
        (SELECT Codigo FROM dbo.DOCUMENTO_MAESTRO WHERE Codigo = @codigo),
        @documento,
        (SELECT ID FROM dbo.REQUERIMIENTO WHERE ID = @Requerimiento),
        @Campo,
        CASE WHEN @Requerimiento IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.REQUERIMIENTO WHERE ID = @Requerimiento)
             THEN CONCAT(@Requerimiento, N' · ', @Antes) ELSE @Antes END,
        @Despues);",
                new { usuario, c.Accion, codigo, documento = Corto(documento, 300), c.Requerimiento, c.Campo,
                      Antes = Corto(c.Antes, 2000), Despues = Corto(c.Despues, 2000) }, tx);
    }

    private static string? Corto(string? texto, int max) =>
        texto is null ? null : texto.Length <= max ? texto : texto[..(max - 1)] + "…";

    // Valores comparables: vacío = null, sin espacios sobrantes.
    private static string? V(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    private static string SiNo(bool b) => b ? "Sí" : "No";
    private static string? Num(decimal? d) => d?.ToString("0.##", CultureInfo.InvariantCulture);
    private static string Normas(DocumentoEdicion d) =>
        string.Join(" + ", new[] { d.Iso20000 ? "ISO 20000" : null, d.Iso27001 ? "ISO 27001" : null }.Where(x => x is not null));

    private static void Comparar(List<Cambio> lista, string accion, string? req, string campo, string? antes, string? despues)
    {
        if (!string.Equals(V(antes), V(despues), StringComparison.Ordinal))
            lista.Add(new Cambio(accion, req, campo, V(antes), V(despues)));
    }

    // Qué cambió entre lo que había en la base y lo que se guarda.
    private static List<Cambio> Diferencias(DocumentoEdicion? viejo, DocumentoEdicion nuevo)
    {
        var lista = new List<Cambio>();
        if (viejo is null)
        {
            lista.Add(new Cambio("Creó documento", Despues: $"Código {nuevo.Codigo} · {nuevo.Nombre.Trim()}"));
            foreach (var r in nuevo.Requerimientos.Where(x => !string.IsNullOrWhiteSpace(x.Id)))
                lista.Add(new Cambio("Agregó requerimiento", r.Id.Trim(), Despues: Resumen(r)));
            return lista;
        }

        const string doc = "Editó documento";
        Comparar(lista, doc, null, "Código", viejo.Codigo.ToString(), nuevo.Codigo.ToString());
        Comparar(lista, doc, null, "Nombre", viejo.Nombre, nuevo.Nombre);
        Comparar(lista, doc, null, "Categoría", viejo.Categoria, nuevo.Categoria);
        Comparar(lista, doc, null, "Tipo", viejo.Tipo, nuevo.Tipo);
        Comparar(lista, doc, null, "Prioridad", viejo.Prioridad, nuevo.Prioridad);
        Comparar(lista, doc, null, "Orden de elaboración", Num(viejo.Orden), Num(nuevo.Orden));
        Comparar(lista, doc, null, "Descripción", viejo.Descripcion, nuevo.Descripcion);
        Comparar(lista, doc, null, "Comentarios", viejo.Comentarios, nuevo.Comentarios);
        Comparar(lista, doc, null, "Archivo del documento", viejo.ArchivoPdf, nuevo.ArchivoPdf);
        Comparar(lista, doc, null, "Autor", viejo.Autor, nuevo.Autor);
        Comparar(lista, doc, null, "Fecha de entrega", viejo.FechaEntrega?.ToString("dd/MM/yyyy"), nuevo.FechaEntrega?.ToString("dd/MM/yyyy"));
        Comparar(lista, doc, null, "Normas", Normas(viejo), Normas(nuevo));

        var antes = viejo.Requerimientos.ToDictionary(r => r.Id, StringComparer.OrdinalIgnoreCase);
        var siguen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in nuevo.Requerimientos.Where(x => !string.IsNullOrWhiteSpace(x.Id)))
        {
            var id = r.Id.Trim();
            if (!r.Existente || !antes.TryGetValue(id, out var o))
            {
                lista.Add(new Cambio("Agregó requerimiento", id, Despues: Resumen(r)));
                continue;
            }
            siguen.Add(id);
            const string req = "Editó requerimiento", eva = "Editó evaluación";
            Comparar(lista, req, id, "Realizado", SiNo(o.Realizado), SiNo(r.Realizado));
            Comparar(lista, req, id, "Cláusula", o.Clausula, r.Clausula);
            Comparar(lista, req, id, "Requisito ISO", o.Requisito, r.Requisito);
            Comparar(lista, req, id, "Norma", o.Norma, r.Norma);
            Comparar(lista, req, id, "Evidencia esperada", o.EvidenciaEsperada, r.EvidenciaEsperada);
            Comparar(lista, req, id, "Tipo de evidencia", o.TipoEvidencia, r.TipoEvidencia);
            Comparar(lista, req, id, "Responsable", o.Responsable, r.Responsable);
            Comparar(lista, req, id, "Criticidad", o.Criticidad, r.Criticidad);
            Comparar(lista, eva, id, "Resultado", o.Resultado, r.Resultado);
            Comparar(lista, eva, id, "Sección donde se cumple", o.Seccion, r.Seccion);
            Comparar(lista, eva, id, "Página", o.PaginaDocumento?.ToString(), r.PaginaDocumento?.ToString());
            Comparar(lista, eva, id, "Comentario", o.Comentario, r.Comentario);
        }
        foreach (var o in viejo.Requerimientos.Where(x => !siguen.Contains(x.Id)))
            lista.Add(new Cambio("Quitó requerimiento", o.Id, Antes: Resumen(o)));
        return lista;
    }

    private static string Resumen(RequerimientoEdicion r) =>
        string.Join(" · ", new[] { V(r.Clausula), V(r.Requisito), r.Realizado ? "Realizado" : null }.Where(x => x is not null));

    // ---------------- Leer la bitácora ----------------

    // Quién hizo el último cambio de cada documento y de cada requerimiento (para mostrar su nombre junto a ellos).
    public async Task<UltimosCambios> UltimosCambiosAsync()
    {
        await using var cn = Conexion();
        using var lector = await cn.QueryMultipleAsync(@"
SELECT x.Codigo_Documento AS Clave, x.Usuario, x.Fecha, u.Nombre FROM (
    SELECT Codigo_Documento, Usuario, Fecha,
           ROW_NUMBER() OVER (PARTITION BY Codigo_Documento ORDER BY Fecha DESC, ID_Bitacora DESC) AS n
    FROM dbo.BITACORA_CAMBIOS WHERE Codigo_Documento IS NOT NULL AND " + DesdeSql + @") x
LEFT JOIN dbo.USUARIO u ON u.Usuario = x.Usuario
WHERE x.n = 1;

SELECT x.ID_Requerimiento AS Clave, x.Usuario, x.Fecha, u.Nombre FROM (
    SELECT ID_Requerimiento, Usuario, Fecha,
           ROW_NUMBER() OVER (PARTITION BY ID_Requerimiento ORDER BY Fecha DESC, ID_Bitacora DESC) AS n
    FROM dbo.BITACORA_CAMBIOS WHERE ID_Requerimiento IS NOT NULL AND " + DesdeSql + @") x
LEFT JOIN dbo.USUARIO u ON u.Usuario = x.Usuario
WHERE x.n = 1;");
        var docs = (await lector.ReadAsync<(int Clave, string Usuario, DateTime Fecha, string? Nombre)>())
            .ToDictionary(x => x.Clave, x => new UltimoCambio(x.Usuario, x.Fecha, x.Nombre));
        var reqs = (await lector.ReadAsync<(string Clave, string Usuario, DateTime Fecha, string? Nombre)>())
            .ToDictionary(x => x.Clave, x => new UltimoCambio(x.Usuario, x.Fecha, x.Nombre), StringComparer.OrdinalIgnoreCase);
        return new UltimosCambios(docs, reqs);
    }

    // Todos los cambios de un requerimiento.
    public async Task<List<BitacoraFila>> HistorialRequerimientoAsync(string idRequerimiento)
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<BitacoraFila>(@"
SELECT b.ID_Bitacora AS Id, b.Fecha, b.Usuario, u.Nombre AS NombreUsuario, b.Accion, b.Codigo_Documento AS CodigoDocumento, b.Documento,
       b.ID_Requerimiento AS IdRequerimiento, b.Campo, b.Valor_Anterior AS ValorAnterior, b.Valor_Nuevo AS ValorNuevo
FROM dbo.BITACORA_CAMBIOS b
LEFT JOIN dbo.USUARIO u ON u.Usuario = b.Usuario
WHERE b.ID_Requerimiento = @idRequerimiento AND b." + DesdeSql + @"
ORDER BY b.Fecha DESC, b.ID_Bitacora DESC;", new { idRequerimiento })).ToList();
    }

    public async Task<List<BitacoraFila>> BitacoraAsync(int? codigoDocumento = null)
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<BitacoraFila>(@"
SELECT TOP (5000) b.ID_Bitacora AS Id, b.Fecha, b.Usuario, u.Nombre AS NombreUsuario, b.Accion, b.Codigo_Documento AS CodigoDocumento, b.Documento,
       b.ID_Requerimiento AS IdRequerimiento, b.Campo, b.Valor_Anterior AS ValorAnterior, b.Valor_Nuevo AS ValorNuevo
FROM dbo.BITACORA_CAMBIOS b
LEFT JOIN dbo.USUARIO u ON u.Usuario = b.Usuario
WHERE (@codigoDocumento IS NULL OR b.Codigo_Documento = @codigoDocumento) AND b." + DesdeSql + @"
ORDER BY b.Fecha DESC, b.ID_Bitacora DESC;", new { codigoDocumento })).ToList();
    }
}
