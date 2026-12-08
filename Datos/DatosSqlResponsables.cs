using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace TrackIN.Datos;

// Responsables de la liberación (tabla RESPONSABLE_PASO): quién puede marcar cada paso, como titular o suplente.
// Cada cuenta tiene una función (FuncionLiberacion): el Administrador la elige en "Usuarios y roles".
//   Revisión de control documental y Publicación: los asignados.
//   Autorización: los asignados a alguna de las normas que cubre el documento (basta con uno).
//   Difusión: el autor del documento (DOCUMENTO_MAESTRO.Autor) y los suplentes asignados.
// Quien marca como suplente debe escribir el motivo.
public sealed partial class DatosSql
{
    private const string SqlResponsables = @"
SELECT r.ID_Responsable AS Id, r.Paso, r.Norma, r.Usuario, r.Tipo, u.Nombre AS NombreUsuario
FROM dbo.RESPONSABLE_PASO r
JOIN dbo.USUARIO u ON u.Usuario = r.Usuario
WHERE u.Activo = 1
ORDER BY r.Paso, r.Norma, CASE r.Tipo WHEN N'Titular' THEN 0 ELSE 1 END, r.Usuario;";

    public async Task<List<ResponsablePaso>> ResponsablesAsync()
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<ResponsablePaso>(SqlResponsables)).ToList();
    }

    // Cuentas activas y habilitadas, para elegir autor o responsables.
    public async Task<List<UsuarioCorto>> UsuariosActivosAsync()
    {
        await using var cn = Conexion();
        return (await cn.QueryAsync<UsuarioCorto>(@"
SELECT Usuario, Nombre FROM dbo.USUARIO
WHERE Activo = 1 AND Confirmado = 1 AND Contrasena IS NOT NULL
ORDER BY ISNULL(Nombre, Usuario);")).ToList();
    }

    // Cambia la función de una persona en la liberación (solo Administrador; nadie cambia la suya).
    public Task CambiarFuncionAsync(string usuario, string funcion) => EnTransaccion(async (cn, tx) =>
    {
        await ExigirRolAsync(cn, tx, Rol.Administrador);
        usuario = usuario.Trim().ToLowerInvariant();
        if (string.Equals(usuario, usuarioActual, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Tu propia función la cambia otro Administrador.");
        var nueva = FuncionLiberacion.Lista.FirstOrDefault(f => f.Nombre == funcion);
        if (nueva is null && funcion != FuncionLiberacion.Ninguna) throw new InvalidOperationException("Elige una función.");
        if (await cn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.USUARIO WHERE Usuario = @usuario AND Activo = 1;", new { usuario }, tx) == 0)
            throw new InvalidOperationException("Ese usuario ya no tiene acceso.");

        var antes = FuncionLiberacion.De(await cn.QueryAsync<ResponsablePaso>(
            "SELECT ID_Responsable AS Id, Paso, Norma, Usuario, Tipo, CAST(NULL AS NVARCHAR(150)) AS NombreUsuario FROM dbo.RESPONSABLE_PASO WHERE Usuario = @usuario;", new { usuario }, tx));
        if (antes == funcion) return;
        await cn.ExecuteAsync("DELETE FROM dbo.RESPONSABLE_PASO WHERE Usuario = @usuario;", new { usuario }, tx);
        foreach (var (paso, norma, tipo) in nueva?.Pasos ?? Array.Empty<(string, string?, string)>())
            await cn.ExecuteAsync("INSERT INTO dbo.RESPONSABLE_PASO (Paso, Norma, Usuario, Tipo) VALUES (@paso, @norma, @usuario, @tipo);",
                new { paso, norma, usuario, tipo }, tx);
        await RegistrarAsync(cn, tx, null, $"Usuario: {usuario}", new[] { new Cambio("Cambió función", null, "Función", antes, funcion) });
    });

    // ¿Puede el usuario de la sesión marcar (o desmarcar) este paso en este documento? Regresa si es suplente.
    // Lanza un aviso claro si no puede.
    private static async Task<bool> ExigirResponsableAsync(SqlConnection cn, IDbTransaction tx, int codigo, string paso)
    {
        if (usuarioActual is null) throw new InvalidOperationException("Inicia sesión primero.");
        var activo = await cn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.USUARIO WHERE Usuario = @usuarioActual AND Activo = 1;",
            new { usuarioActual }, tx);
        if (activo == 0) throw new InvalidOperationException("Tu cuenta no tiene acceso.");

        if (paso == LiberacionDoc.Difusion)
        {
            var autor = await cn.ExecuteScalarAsync<string?>("SELECT Autor FROM dbo.DOCUMENTO_MAESTRO WHERE Codigo = @codigo;", new { codigo }, tx);
            if (string.Equals(autor, usuarioActual, StringComparison.OrdinalIgnoreCase)) return false;
        }

        var tipos = (await cn.QueryAsync<string>(@"
SELECT r.Tipo FROM dbo.RESPONSABLE_PASO r
WHERE r.Paso = @paso AND r.Usuario = @usuarioActual
  AND (r.Norma IS NULL OR r.Norma IN (SELECT n.Norma FROM dbo.DOCUMENTO_NORMA n WHERE n.Codigo = @codigo));",
            new { paso, usuarioActual, codigo }, tx)).ToList();
        if (tipos.Contains(ResponsablePaso.Titular)) return false;
        if (tipos.Contains(ResponsablePaso.Suplente)) return true;
        throw new InvalidOperationException(paso == LiberacionDoc.Difusion
            ? "La difusión la marca el autor del documento o el Director (suplente)."
            : $"\"{paso}\" no le toca a tu función. Las funciones las asigna el Administrador en Usuarios y roles.");
    }
}
