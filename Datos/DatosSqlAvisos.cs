using Dapper;

namespace TrackIN.Datos;

// Avisos por correo: el interruptor (CONFIGURACION_APP, clave AvisosCorreo) y el registro de avisos enviados
// (AVISO_CORREO), que evita mandar el mismo aviso dos veces. El envío lo hace Servicios/AvisosCorreo.
public sealed partial class DatosSql
{
    private const string ClaveAvisos = "AvisosCorreo";

    public async Task<bool> AvisosCorreoEncendidosAsync()
    {
        await using var cn = Conexion();
        return await cn.ExecuteScalarAsync<string?>("SELECT Valor FROM dbo.CONFIGURACION_APP WHERE Clave = @ClaveAvisos;", new { ClaveAvisos }) == "1";
    }

    public Task CambiarAvisosCorreoAsync(bool encendido) => EnTransaccion(async (cn, tx) =>
    {
        await ExigirRolAsync(cn, tx, Rol.Administrador);
        var antes = await cn.ExecuteScalarAsync<string?>("SELECT Valor FROM dbo.CONFIGURACION_APP WITH (UPDLOCK) WHERE Clave = @ClaveAvisos;", new { ClaveAvisos }, tx) == "1";
        if (antes == encendido) return;
        await cn.ExecuteAsync(@"
MERGE dbo.CONFIGURACION_APP AS c USING (SELECT @ClaveAvisos AS Clave) AS s ON c.Clave = s.Clave
WHEN MATCHED THEN UPDATE SET Valor = @valor, Usuario = @usuarioActual, Fecha_Cambio = SYSDATETIME()
WHEN NOT MATCHED THEN INSERT (Clave, Valor, Usuario) VALUES (@ClaveAvisos, @valor, @usuarioActual);",
            new { ClaveAvisos, valor = encendido ? "1" : "0", usuarioActual }, tx);
        await RegistrarAsync(cn, tx, null, "Avisos por correo",
            new[] { new Cambio(encendido ? "Encendió avisos por correo" : "Apagó avisos por correo", null, "Avisos por correo",
                               antes ? "Encendidos" : "Apagados", encendido ? "Encendidos" : "Apagados") });
    });

    public async Task<List<AvisoCorreo>> UltimosAvisosAsync(int cuantos = 30)
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<AvisoCorreo>(@"
SELECT TOP (@cuantos) a.ID_Aviso AS Id, a.Codigo, d.Documento_Maestro AS Documento, a.Usuario, u.Nombre AS NombreUsuario,
       a.Tipo, a.Paso, a.Vence, a.Fecha
FROM dbo.AVISO_CORREO a
JOIN dbo.DOCUMENTO_MAESTRO d ON d.Codigo = a.Codigo
LEFT JOIN dbo.USUARIO u ON u.Usuario = a.Usuario
ORDER BY a.Fecha DESC, a.ID_Aviso DESC;", new { cuantos })).ToList();
    }

    // Aparta el aviso antes de mandarlo: regresa su Id, o null si ese mismo aviso ya se había mandado.
    public async Task<int?> ApartarAvisoAsync(int codigo, string usuario, string tipo, string paso, DateTime? vence)
    {
        await using var cn = Conexion();
        return await cn.ExecuteScalarAsync<int?>(@"
IF NOT EXISTS (SELECT 1 FROM dbo.AVISO_CORREO WITH (UPDLOCK, HOLDLOCK)
               WHERE Codigo = @codigo AND Usuario = @usuario AND Tipo = @tipo AND Paso = @paso
                 AND ((Vence IS NULL AND @vence IS NULL) OR Vence = @vence))
BEGIN
    INSERT INTO dbo.AVISO_CORREO (Codigo, Usuario, Tipo, Paso, Vence) VALUES (@codigo, @usuario, @tipo, @paso, @vence);
    SELECT CAST(SCOPE_IDENTITY() AS INT);
END", new { codigo, usuario, tipo, paso, vence = vence?.Date });
    }

    // Si el correo no se pudo mandar, se quita para intentarlo la próxima vez.
    public async Task AnularAvisoAsync(int id)
    {
        await using var cn = Conexion();
        await cn.ExecuteAsync("DELETE FROM dbo.AVISO_CORREO WHERE ID_Aviso = @id;", new { id });
    }
}
