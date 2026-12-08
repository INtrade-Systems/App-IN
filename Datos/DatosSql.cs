using System.Data;
using System.Text.RegularExpressions;
using Dapper;
using Microsoft.Data.SqlClient;

namespace TrackIN.Datos;

// Versión REAL: lee y guarda en SQL Server (CatalogoMaestroISO). Se activa en MainWindow.xaml.cs.
// Lee y escribe directo en las TABLAS (las vistas HOJA_* se quedan para consultar desde SQL).
public sealed partial class DatosSql : ITrackInDatos
{
    // Dónde está la base: en appsettings.json, junto a TrackIN.exe (ConnectionStrings:CatalogoMaestroISO).
    // Para apuntar a otro servidor solo se edita ese archivo; no hay que recompilar.
    private static readonly Lazy<string> Cadena = new(Configuracion.CadenaConexion);

    private static SqlConnection Conexion() => new(Cadena.Value);

    // ---------------- LEER ----------------
    // Los documentos al 100% salen de las hojas y pasan al apartado "Completados" (no se borran).
    // Si a uno se le desmarca un requerimiento, regresa solo a las hojas.

    private const string SqlDocumentos = @"
SELECT d.Orden_de_elaboracion AS Orden, d.Codigo, d.Documento_Maestro AS Documento, d.Categoria, d.Tipo,
       CASE WHEN EXISTS (SELECT 1 FROM dbo.DOCUMENTO_NORMA n WHERE n.Codigo = d.Codigo AND n.Norma = N'ISO 20000') THEN N'✔' ELSE N'' END AS Iso20000,
       CASE WHEN EXISTS (SELECT 1 FROM dbo.DOCUMENTO_NORMA n WHERE n.Codigo = d.Codigo AND n.Norma = N'ISO 27001') THEN N'✔' ELSE N'' END AS Iso27001,
       d.Prioridad, t.Total AS Requerimientos, t.Hechos AS Completados,
       CAST(CASE WHEN t.Total = 0 THEN 0 ELSE 100.0 * t.Hechos / t.Total END AS DECIMAL(5,1)) AS Avance,
       d.Descripcion, d.Comentarios, d.Archivo_PDF AS ArchivoPdf, CASE WHEN d.Activo = 1 THEN N'Activo' ELSE N'Archivado' END AS Estado, d.Estado AS EstadoDocumento,
       d.Autor, ua.Nombre AS AutorNombre, d.Fecha_Entrega AS FechaEntrega,
       (SELECT STRING_AGG(n.Norma, N',') FROM dbo.DOCUMENTO_NORMA n WHERE n.Codigo = d.Codigo) AS Normas
FROM dbo.DOCUMENTO_MAESTRO d
LEFT JOIN dbo.USUARIO ua ON ua.Usuario = d.Autor
CROSS APPLY (SELECT COUNT(*) AS Total, ISNULL(SUM(CAST(r.Realizado AS INT)), 0) AS Hechos
             FROM dbo.REQUERIMIENTO r WHERE r.Codigo_Maestro = d.Codigo) t
WHERE d.Activo = 1
  AND CASE WHEN t.Total > 0 AND t.Hechos = t.Total THEN 1 ELSE 0 END = @completos
ORDER BY d.Orden_de_elaboracion, d.Codigo;";

    public async Task<List<DocMaestroFila>> HojaDocMaestroAsync()
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<DocMaestroFila>(SqlDocumentos, new { completos = 0 })).ToList();
    }

    public async Task<List<DocMaestroFila>> DocumentosCompletadosAsync()
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<DocMaestroFila>(SqlDocumentos, new { completos = 1 })).ToList();
    }

    public async Task<List<RequerimientoFila>> HojaRequerimientosAsync()
    {
        const string sql = @"
SELECT r.Numero, r.ID AS Id, r.Clausula, r.Requisito_ISO AS Requisito,
       CASE WHEN r.Realizado = 1 THEN N'Sí' ELSE N'No' END AS Realizado,
       r.Evidencia_Esperada AS EvidenciaEsperada, r.Documento_Probable AS DocumentoProbable,
       r.Codigo_Maestro AS CodigoMaestro, d.Documento_Maestro AS Documento,
       r.Tipo_de_evidencia AS TipoEvidencia, r.Responsable_sugerido AS Responsable,
       r.Criticidad, r.Comentarios, r.Pendiente, r.Norma,
       r.Pagina_norma AS PaginaNorma, n.Archivo_PDF AS ArchivoNorma,
       e.Seccion_evidencia_principal AS Seccion, e.Pagina_documento AS PaginaDocumento, d.Archivo_PDF AS ArchivoDocumento
FROM dbo.REQUERIMIENTO r
JOIN dbo.DOCUMENTO_MAESTRO d ON d.Codigo = r.Codigo_Maestro
LEFT JOIN dbo.NORMA n ON n.Norma = r.Norma
LEFT JOIN dbo.ESTATUS_REQUERIMIENTO e ON e.ID = r.ID
WHERE d.Activo = 1
ORDER BY r.Codigo_Maestro, CASE WHEN r.Numero IS NULL THEN 1 ELSE 0 END, r.Numero, r.ID;";
        await using var cn = Conexion();
        return (await cn.QueryAsync<RequerimientoFila>(sql)).ToList();
    }

    // Todos los requerimientos de todos los documentos (también los completados).
    // Los que todavía no tienen evaluación salen como "sin evaluar".
    public async Task<List<EstatusFila>> HojaEstatusAsync()
    {
        const string sql = @"
SELECT r.Codigo_Maestro AS Documento, d.Documento_Maestro AS NombreDocumento, r.ID AS Id, r.Clausula,
       CAST(CASE WHEN e.ID IS NULL THEN 0 ELSE 1 END AS BIT) AS Evaluado,
       e.Resultado_actual AS Resultado, e.Seccion_evidencia_principal AS Seccion, e.Comentario,
       e.Pagina_documento AS PaginaDocumento, d.Archivo_PDF AS ArchivoDocumento,
       CASE WHEN r.Realizado = 1 THEN N'Sí' ELSE N'No' END AS Realizado
FROM dbo.REQUERIMIENTO r
JOIN dbo.DOCUMENTO_MAESTRO d ON d.Codigo = r.Codigo_Maestro
LEFT JOIN dbo.ESTATUS_REQUERIMIENTO e ON e.ID = r.ID
WHERE d.Activo = 1
ORDER BY r.Codigo_Maestro, CASE WHEN r.Numero IS NULL THEN 1 ELSE 0 END, r.Numero, r.ID;";
        await using var cn = Conexion();
        return (await cn.QueryAsync<EstatusFila>(sql)).ToList();
    }

    // ---------------- Documentos adicionales (formatos, plantillas, reportes...) ----------------
    // Son aparte de los documentos maestros: aquí NO se guardan documentos maestros.

    public async Task<List<DocAdicionalFila>> HojaDocAdicionalesAsync()
    {
        const string sql = @"
SELECT a.Documento, a.Requisito, a.Aporte, a.Resultado, a.ID_Doc_Adicional AS IdDocAdicional,
       (SELECT STRING_AGG(v.ID_Requerimiento, N', ') WITHIN GROUP (ORDER BY v.ID_Requerimiento)
        FROM dbo.DOC_ADICIONAL_REQUERIMIENTO v WHERE v.ID_Doc_Adicional = a.ID_Doc_Adicional) AS Vinculados
FROM dbo.ESTATUS_DOC_ADICIONAL a
ORDER BY a.Documento, a.ID_Doc_Adicional;";
        await using var cn = Conexion();
        return (await cn.QueryAsync<DocAdicionalFila>(sql)).ToList();
    }

    public async Task<List<string>> NombresDocumentosMaestrosAsync()
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<string>("SELECT Documento_Maestro FROM dbo.DOCUMENTO_MAESTRO;")).ToList();
    }

    public Task GuardarDocAdicionalAsync(DocAdicionalEdicion a) => EnTransaccion(async (cn, tx) =>
    {
        var maestro = await cn.ExecuteScalarAsync<int?>(
            "SELECT TOP 1 Codigo FROM dbo.DOCUMENTO_MAESTRO WHERE LTRIM(RTRIM(Documento_Maestro)) = @Documento;",
            new { Documento = a.Documento.Trim() }, tx);
        if (maestro is not null)
            throw new InvalidOperationException(
                $"\"{a.Documento.Trim()}\" es un documento maestro (código {maestro}). Los documentos maestros se registran en \"Nuevo documento\", no aquí.");

        // Cómo estaba antes (para la bitácora)
        var viejo = a.Id == 0 ? null : await cn.QuerySingleOrDefaultAsync<DocAdicionalFila>(@"
SELECT Documento, Requisito, Aporte, Resultado,
       (SELECT STRING_AGG(v.ID_Requerimiento, N', ') WITHIN GROUP (ORDER BY v.ID_Requerimiento)
        FROM dbo.DOC_ADICIONAL_REQUERIMIENTO v WHERE v.ID_Doc_Adicional = @Id) AS Vinculados
FROM dbo.ESTATUS_DOC_ADICIONAL WHERE ID_Doc_Adicional = @Id;", new { a.Id }, tx);

        var p = new { a.Id, Documento = a.Documento.Trim(), Requisito = Nulo(a.Requisito), Aporte = Nulo(a.Aporte), Resultado = Nulo(a.Resultado) };
        var id = a.Id;
        if (id == 0)
            id = await cn.ExecuteScalarAsync<int>(@"
INSERT INTO dbo.ESTATUS_DOC_ADICIONAL (Documento, Requisito, Aporte, Resultado)
VALUES (@Documento, @Requisito, @Aporte, @Resultado);
SELECT CAST(SCOPE_IDENTITY() AS INT);", p, tx);
        else
            await cn.ExecuteAsync(@"
UPDATE dbo.ESTATUS_DOC_ADICIONAL SET Documento = @Documento, Requisito = @Requisito, Aporte = @Aporte, Resultado = @Resultado
WHERE ID_Doc_Adicional = @Id;", p, tx);

        await cn.ExecuteAsync("DELETE FROM dbo.DOC_ADICIONAL_REQUERIMIENTO WHERE ID_Doc_Adicional = @id;", new { id }, tx);
        foreach (var req in a.Vinculados.Select(x => x.Trim()).Where(x => x != "").Distinct(StringComparer.OrdinalIgnoreCase))
            await cn.ExecuteAsync(
                "INSERT INTO dbo.DOC_ADICIONAL_REQUERIMIENTO (ID_Doc_Adicional, ID_Requerimiento) VALUES (@id, @req);",
                new { id, req }, tx);

        var vinculos = string.Join(", ", a.Vinculados.Select(x => x.Trim()).Where(x => x != "")
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
        var cambios = new List<Cambio>();
        if (viejo is null)
            cambios.Add(new Cambio("Creó doc adicional", Despues: string.Join(" · ",
                new[] { p.Documento, V(a.Requisito) }.Where(x => x is not null))));
        else
        {
            const string acc = "Editó doc adicional";
            Comparar(cambios, acc, null, "Documento", viejo.Documento, p.Documento);
            Comparar(cambios, acc, null, "Requisito", viejo.Requisito, a.Requisito);
            Comparar(cambios, acc, null, "Aporte", viejo.Aporte, a.Aporte);
            Comparar(cambios, acc, null, "Resultado", viejo.Resultado, a.Resultado);
            Comparar(cambios, acc, null, "Requerimientos vinculados", viejo.Vinculados, vinculos);
        }
        await RegistrarAsync(cn, tx, null, $"Doc adicional: {p.Documento}", cambios);
    });

    public Task EliminarDocAdicionalAsync(int id) => EnTransaccion(async (cn, tx) =>
    {
        var viejo = await cn.QuerySingleOrDefaultAsync<DocAdicionalFila>(
            "SELECT Documento, Requisito FROM dbo.ESTATUS_DOC_ADICIONAL WHERE ID_Doc_Adicional = @id;", new { id }, tx);
        await cn.ExecuteAsync(@"
DELETE FROM dbo.DOC_ADICIONAL_REQUERIMIENTO WHERE ID_Doc_Adicional = @id;
DELETE FROM dbo.ESTATUS_DOC_ADICIONAL WHERE ID_Doc_Adicional = @id;", new { id }, tx);
        if (viejo is not null)
            await RegistrarAsync(cn, tx, null, $"Doc adicional: {V(viejo.Documento)}",
                new[] { new Cambio("Eliminó doc adicional", Antes: V(viejo.Requisito)) });
    });

    // ---------------- Para el formulario ----------------

    public async Task<List<CategoriaResumen>> CategoriasResumenAsync()
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<CategoriaResumen>(
            "SELECT Categoria, Cantidad FROM dbo.CATEGORIA ORDER BY Cantidad DESC, Categoria;")).ToList();
    }

    public async Task<List<string>> CategoriasAsync()
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<string>("SELECT Categoria FROM dbo.CATEGORIA ORDER BY Categoria;")).ToList();
    }

    public async Task<(int Codigo, decimal Orden)> SiguientesAsync()
    {
        await using var cn = Conexion();
        return await cn.QuerySingleAsync<(int, decimal)>(@"
SELECT ISNULL(MAX(Codigo), 0) + 1, CAST(FLOOR(ISNULL(MAX(Orden_de_elaboracion), 0)) + 1 AS DECIMAL(9,2))
FROM dbo.DOCUMENTO_MAESTRO;");
    }

    public async Task<List<string>> IdsRequerimientosAsync()
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<string>("SELECT ID FROM dbo.REQUERIMIENTO;")).ToList();
    }

    private const string SqlDocumento = @"
SELECT Codigo, Documento_Maestro AS Nombre, Categoria, Tipo, Prioridad, Orden_de_elaboracion AS Orden,
       Descripcion, Comentarios, Archivo_PDF AS ArchivoPdf, Activo, Autor, Fecha_Entrega AS FechaEntrega
FROM dbo.DOCUMENTO_MAESTRO WHERE Codigo = @codigo;

SELECT Norma FROM dbo.DOCUMENTO_NORMA WHERE Codigo = @codigo;

SELECT r.ID AS Id, CAST(1 AS BIT) AS Existente, r.Clausula, r.Requisito_ISO AS Requisito, r.Norma, r.Realizado,
       r.Evidencia_Esperada AS EvidenciaEsperada, r.Tipo_de_evidencia AS TipoEvidencia,
       r.Responsable_sugerido AS Responsable, r.Criticidad,
       e.Resultado_actual AS Resultado, e.Seccion_evidencia_principal AS Seccion,
       e.Pagina_documento AS PaginaDocumento, e.Comentario
FROM dbo.REQUERIMIENTO r
LEFT JOIN dbo.ESTATUS_REQUERIMIENTO e ON e.ID = r.ID
WHERE r.Codigo_Maestro = @codigo
ORDER BY CASE WHEN r.Numero IS NULL THEN 1 ELSE 0 END, r.Numero, r.ID;";

    public async Task<DocumentoEdicion?> DocumentoAsync(int codigo)
    {
        await using var cn = Conexion();
        return await LeerDocumentoAsync(cn, null, codigo);
    }

    private static async Task<DocumentoEdicion?> LeerDocumentoAsync(SqlConnection cn, IDbTransaction? tx, int codigo)
    {
        using var lector = await cn.QueryMultipleAsync(SqlDocumento, new { codigo }, tx);
        var doc = await lector.ReadSingleOrDefaultAsync<DocumentoEdicion>();
        if (doc is null) return null;

        var normas = (await lector.ReadAsync<string>()).ToList();
        doc.Iso20000 = normas.Contains("ISO 20000");
        doc.Iso27001 = normas.Contains("ISO 27001");
        doc.Requerimientos = (await lector.ReadAsync<RequerimientoEdicion>()).ToList();
        return doc;
    }

    // ---------------- GUARDAR ----------------
    // Todo va en una TRANSACCIÓN: o se guarda completo, o no se guarda nada.

    public async Task<string?> NombreDocumentoAsync(int codigo)
    {
        await using var cn = Conexion();
        return await cn.ExecuteScalarAsync<string?>(
            "SELECT Documento_Maestro FROM dbo.DOCUMENTO_MAESTRO WHERE Codigo = @codigo;", new { codigo });
    }

    // ---- Códigos seguidos ----
    // La base no deja cambiar el código directamente (sus requerimientos lo usan), así que se copia el
    // documento con el código nuevo, se le pasan sus normas y requerimientos, y se borra el viejo.
    private static async Task CambiarCodigoAsync(SqlConnection cn, IDbTransaction tx, int de, int a)
    {
        await cn.ExecuteAsync(@"
INSERT INTO dbo.DOCUMENTO_MAESTRO (Codigo, Documento_Maestro, Categoria, Tipo, Prioridad, Orden_de_elaboracion,
                                   Descripcion, Comentarios, Activo, Archivo_PDF, Estado, Autor, Fecha_Entrega)
SELECT @a, Documento_Maestro, Categoria, Tipo, Prioridad, Orden_de_elaboracion, Descripcion, Comentarios, Activo, Archivo_PDF, Estado, Autor, Fecha_Entrega
FROM dbo.DOCUMENTO_MAESTRO WHERE Codigo = @de;
UPDATE dbo.DOCUMENTO_NORMA SET Codigo = @a WHERE Codigo = @de;
UPDATE dbo.REQUERIMIENTO SET Codigo_Maestro = @a WHERE Codigo_Maestro = @de;
UPDATE dbo.BITACORA_CAMBIOS SET Codigo_Documento = @a WHERE Codigo_Documento = @de;
UPDATE dbo.LIBERACION_DOCUMENTO SET Codigo = @a WHERE Codigo = @de;
UPDATE dbo.EVIDENCIA_DIFUSION SET Codigo = @a WHERE Codigo = @de;
UPDATE dbo.AVISO_CORREO SET Codigo = @a WHERE Codigo = @de;
DELETE FROM dbo.DOCUMENTO_MAESTRO WHERE Codigo = @de;", new { de, a }, tx);
    }

    // Hace lugar en "desde": recorre un lugar hacia arriba los documentos seguidos a partir de ese código,
    // solo hasta el primer hueco (si el 15 está libre, el 10 empuja al 11… y el 14 pasa al 15; los demás no se mueven).
    private static async Task HacerLugarAsync(SqlConnection cn, IDbTransaction tx, int desde)
    {
        var codigos = (await cn.QueryAsync<int>(
            "SELECT Codigo FROM dbo.DOCUMENTO_MAESTRO WHERE Codigo >= @desde ORDER BY Codigo;", new { desde }, tx)).ToList();
        var bloque = new List<int>();
        foreach (var c in codigos)
        {
            if (c != desde + bloque.Count) break;   // llegó a un hueco
            bloque.Add(c);
        }
        for (var k = bloque.Count - 1; k >= 0; k--)
            await CambiarCodigoAsync(cn, tx, bloque[k], bloque[k] + 1);
    }

    public Task GuardarDocumentoAsync(DocumentoEdicion d, bool recorrer = false) => EnTransaccion(async (cn, tx) =>
    {
        if (recorrer) await HacerLugarAsync(cn, tx, d.Codigo);
        await cn.ExecuteAsync(@"
INSERT INTO dbo.DOCUMENTO_MAESTRO (Codigo, Documento_Maestro, Categoria, Tipo, Prioridad, Orden_de_elaboracion,
                                   Descripcion, Comentarios, Archivo_PDF, Autor, Fecha_Entrega)
VALUES (@Codigo, @Nombre, @Categoria, @Tipo, @Prioridad, @Orden, @Descripcion, @Comentarios, @ArchivoPdf, @Autor, @FechaEntrega);",
            ParametrosDocumento(d), tx);

        await GuardarNormasAsync(cn, tx, d);
        await GuardarRequerimientosAsync(cn, tx, d);
        await RegistrarAsync(cn, tx, d.Codigo, d.Nombre.Trim(), Diferencias(null, d));
    });

    public async Task<int> ActualizarDocumentoAsync(DocumentoEdicion d, int codigoOriginal, bool recorrer = false)
    {
        await EnTransaccion(async (cn, tx) =>
        {
            var viejo = await LeerDocumentoAsync(cn, tx, codigoOriginal);   // cómo estaba, para la bitácora
            if (d.Codigo != codigoOriginal)
            {
                // Se aparta el documento (código temporal -1), se hace lugar si se pidió y se coloca en su código nuevo.
                // Su código anterior queda libre: los demás documentos no se mueven.
                await CambiarCodigoAsync(cn, tx, codigoOriginal, -1);
                if (recorrer) await HacerLugarAsync(cn, tx, d.Codigo);
                await CambiarCodigoAsync(cn, tx, -1, d.Codigo);
            }
            await ActualizarEnAsync(cn, tx, d);
            await RegistrarAsync(cn, tx, d.Codigo, d.Nombre.Trim(), Diferencias(viejo, d));
        });
        return d.Codigo;
    }

    private static async Task ActualizarEnAsync(SqlConnection cn, IDbTransaction tx, DocumentoEdicion d)
    {
        var filas = await cn.ExecuteAsync(@"
UPDATE dbo.DOCUMENTO_MAESTRO
SET Documento_Maestro = @Nombre, Categoria = @Categoria, Tipo = @Tipo, Prioridad = @Prioridad,
    Orden_de_elaboracion = @Orden, Descripcion = @Descripcion, Comentarios = @Comentarios, Archivo_PDF = @ArchivoPdf,
    Autor = @Autor, Fecha_Entrega = @FechaEntrega
WHERE Codigo = @Codigo;", ParametrosDocumento(d), tx);
        if (filas == 0) throw new InvalidOperationException($"El documento {d.Codigo} ya no existe.");

        await cn.ExecuteAsync("DELETE FROM dbo.DOCUMENTO_NORMA WHERE Codigo = @Codigo;", new { d.Codigo }, tx);
        await GuardarNormasAsync(cn, tx, d);

        // Requerimientos que se quitaron en la pantalla: se borran con su evaluación y sus vínculos.
        var enBase = (await cn.QueryAsync<string>(
            "SELECT ID FROM dbo.REQUERIMIENTO WHERE Codigo_Maestro = @Codigo;", new { d.Codigo }, tx)).ToList();
        var siguen = d.Requerimientos.Where(r => r.Existente).Select(r => r.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var quitados = enBase.Where(id => !siguen.Contains(id)).ToList();
        if (quitados.Count > 0)
            await cn.ExecuteAsync(@"
DELETE FROM dbo.DOC_ADICIONAL_REQUERIMIENTO WHERE ID_Requerimiento IN @quitados;
DELETE FROM dbo.ESTATUS_REQUERIMIENTO WHERE ID IN @quitados;
DELETE FROM dbo.REQUERIMIENTO WHERE ID IN @quitados;", new { quitados }, tx);

        await GuardarRequerimientosAsync(cn, tx, d);
    }

    public Task EliminarDocumentoAsync(int codigo) => EnTransaccion(async (cn, tx) =>
    {
        var viejo = await LeerDocumentoAsync(cn, tx, codigo);
        // Su historial se conserva con el nombre; deja de apuntar al código porque ese código queda libre.
        await cn.ExecuteAsync("UPDATE dbo.BITACORA_CAMBIOS SET Codigo_Documento = NULL WHERE Codigo_Documento = @codigo;",
            new { codigo }, tx);
        if (viejo is not null)
            await RegistrarAsync(cn, tx, null, viejo.Nombre, new[]
            {
                new Cambio("Eliminó documento",
                    Antes: $"Código {codigo} · {viejo.Requerimientos.Count} requerimientos, {viejo.Requerimientos.Count(r => r.Realizado)} realizados")
            });
        await cn.ExecuteAsync(@"
DELETE v FROM dbo.DOC_ADICIONAL_REQUERIMIENTO v JOIN dbo.REQUERIMIENTO r ON r.ID = v.ID_Requerimiento WHERE r.Codigo_Maestro = @codigo;
DELETE e FROM dbo.ESTATUS_REQUERIMIENTO e JOIN dbo.REQUERIMIENTO r ON r.ID = e.ID WHERE r.Codigo_Maestro = @codigo;
DELETE FROM dbo.REQUERIMIENTO WHERE Codigo_Maestro = @codigo;
DELETE FROM dbo.DOCUMENTO_NORMA WHERE Codigo = @codigo;
DELETE FROM dbo.LIBERACION_DOCUMENTO WHERE Codigo = @codigo;
DELETE FROM dbo.EVIDENCIA_DIFUSION WHERE Codigo = @codigo;
DELETE FROM dbo.AVISO_CORREO WHERE Codigo = @codigo;
DELETE FROM dbo.DOCUMENTO_MAESTRO WHERE Codigo = @codigo;", new { codigo }, tx);
        // Los demás documentos conservan su código: el del documento eliminado queda libre.
    });

    public Task MarcarRealizadoAsync(string idRequerimiento, bool realizado) => EnTransaccion(async (cn, tx) =>
    {
        var antes = await cn.QuerySingleOrDefaultAsync<(bool Realizado, int Codigo, string Documento)>(@"
SELECT r.Realizado, r.Codigo_Maestro, d.Documento_Maestro
FROM dbo.REQUERIMIENTO r JOIN dbo.DOCUMENTO_MAESTRO d ON d.Codigo = r.Codigo_Maestro
WHERE r.ID = @idRequerimiento;", new { idRequerimiento }, tx);
        await cn.ExecuteAsync("UPDATE dbo.REQUERIMIENTO SET Realizado = @realizado WHERE ID = @idRequerimiento;",
            new { idRequerimiento, realizado }, tx);
        if (antes.Documento is not null && antes.Realizado != realizado)
            await RegistrarAsync(cn, tx, antes.Codigo, antes.Documento, new[]
            {
                new Cambio("Marcó requerimiento", idRequerimiento, "Realizado", SiNo(antes.Realizado), SiNo(realizado))
            });
    });

    // ---------------- Piezas compartidas ----------------

    private static async Task EnTransaccion(Func<SqlConnection, IDbTransaction, Task> trabajo)
    {
        await using var cn = Conexion();
        await cn.OpenAsync();
        await using var tx = await cn.BeginTransactionAsync();
        try
        {
            await trabajo(cn, tx);
            await tx.CommitAsync();
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)   // llave repetida
        {
            await tx.RollbackAsync();
            var valor = Regex.Match(ex.Message, @"\((.*?)\)\.?\s*$", RegexOptions.Multiline).Groups[1].Value;
            throw new InvalidOperationException(ex.Message.Contains("PK_DOCUMENTO_MAESTRO")
                ? $"Ya existe un documento con el código {valor}."
                : $"El ID de requerimiento {valor} ya existe en la base.", ex);
        }
        catch
        {
            await tx.RollbackAsync();   // algo falló: se deshace todo
            throw;
        }
    }

    private static object ParametrosDocumento(DocumentoEdicion d) => new
    {
        d.Codigo,
        Nombre = d.Nombre.Trim(),
        Categoria = Nulo(d.Categoria),
        Tipo = Nulo(d.Tipo),
        Prioridad = Nulo(d.Prioridad),
        d.Orden,
        Descripcion = Nulo(d.Descripcion),
        Comentarios = Nulo(d.Comentarios),
        ArchivoPdf = Nulo(d.ArchivoPdf),
        Autor = Nulo(d.Autor),
        FechaEntrega = d.FechaEntrega?.Date
    };

    private static async Task GuardarNormasAsync(SqlConnection cn, IDbTransaction tx, DocumentoEdicion d)
    {
        if (d.Iso20000)
            await cn.ExecuteAsync("INSERT INTO dbo.DOCUMENTO_NORMA (Codigo, Norma) VALUES (@Codigo, N'ISO 20000');", new { d.Codigo }, tx);
        if (d.Iso27001)
            await cn.ExecuteAsync("INSERT INTO dbo.DOCUMENTO_NORMA (Codigo, Norma) VALUES (@Codigo, N'ISO 27001');", new { d.Codigo }, tx);
    }

    // Inserta los nuevos, actualiza los existentes y deja su evaluación (estatus) al día.
    private static async Task GuardarRequerimientosAsync(SqlConnection cn, IDbTransaction tx, DocumentoEdicion d)
    {
        foreach (var r in d.Requerimientos.Where(x => !string.IsNullOrWhiteSpace(x.Id)))
        {
            var p = new
            {
                Id = r.Id.Trim(),
                Clausula = Nulo(r.Clausula),
                Requisito = Nulo(r.Requisito),
                r.Realizado,
                d.Codigo,
                r.Norma,
                Evidencia = Nulo(r.EvidenciaEsperada),
                TipoEvidencia = Nulo(r.TipoEvidencia),
                Responsable = Nulo(r.Responsable),
                Criticidad = Nulo(r.Criticidad),
                Resultado = Nulo(r.Resultado),
                Seccion = Nulo(r.Seccion),
                r.PaginaDocumento,
                Comentario = Nulo(r.Comentario)
            };

            if (r.Existente)
                await cn.ExecuteAsync(@"
UPDATE dbo.REQUERIMIENTO
SET Clausula = @Clausula, Requisito_ISO = @Requisito, Realizado = @Realizado, Norma = @Norma,
    Evidencia_Esperada = @Evidencia, Tipo_de_evidencia = @TipoEvidencia,
    Responsable_sugerido = @Responsable, Criticidad = @Criticidad
WHERE ID = @Id;", p, tx);
            else
                await cn.ExecuteAsync(@"
INSERT INTO dbo.REQUERIMIENTO (ID, Numero, Clausula, Requisito_ISO, Realizado, Codigo_Maestro, Norma,
                               Evidencia_Esperada, Tipo_de_evidencia, Responsable_sugerido, Criticidad)
VALUES (@Id, (SELECT ISNULL(MAX(Numero), 0) + 1 FROM dbo.REQUERIMIENTO), @Clausula, @Requisito, @Realizado,
        @Codigo, @Norma, @Evidencia, @TipoEvidencia, @Responsable, @Criticidad);", p, tx);

            // Evaluación: si quedó vacía se quita; si tiene algo, se crea o actualiza.
            if (r.TieneEvaluacion)
                await cn.ExecuteAsync(@"
UPDATE dbo.ESTATUS_REQUERIMIENTO
SET Resultado_actual = @Resultado, Seccion_evidencia_principal = @Seccion,
    Pagina_documento = @PaginaDocumento, Comentario = @Comentario
WHERE ID = @Id;
IF @@ROWCOUNT = 0
    INSERT INTO dbo.ESTATUS_REQUERIMIENTO (ID, Resultado_actual, Seccion_evidencia_principal, Pagina_documento, Comentario)
    VALUES (@Id, @Resultado, @Seccion, @PaginaDocumento, @Comentario);", p, tx);
            else if (r.Existente)
                await cn.ExecuteAsync("DELETE FROM dbo.ESTATUS_REQUERIMIENTO WHERE ID = @Id;", p, tx);
        }
    }

    private static string? Nulo(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
