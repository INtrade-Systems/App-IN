using Dapper;
using TrackIN.Utilidades;

namespace TrackIN.Datos;

// Usuarios de TrackIN: tabla USUARIO (Usuario = correo, Rol, Activo, Contrasena, Nombre, Confirmado).
// Cada quien entra con su correo y su contraseña; la app decide qué puede hacer según su rol.
// BITACORA_CAMBIOS.Usuario apunta a USUARIO.Usuario: cada cambio queda a nombre de quien inició sesión.
public sealed partial class DatosSql
{
    // Quién inició sesión en esta app (lo usa la bitácora).
    private string? usuarioActual;   // cada persona que entra tiene su propia copia de DatosSql

    private static string Correo(string correo)
    {
        correo = correo.Trim().ToLowerInvariant();
        var dominio = Configuracion.DominioCorreo();
        if (correo.Length is < 3 or > 256 || correo.Count(c => c == '@') != 1 || correo.StartsWith('@') || correo.Contains(' '))
            throw new InvalidOperationException("Escribe un correo válido.");
        if (dominio is not null && !correo.EndsWith("@" + dominio))
            throw new InvalidOperationException($"El correo debe ser @{dominio}.");
        return correo;
    }

    public async Task<bool> HayAdministradorAsync()
    {
        await using var cn = Conexion();
        return await cn.ExecuteScalarAsync<bool>(@"
SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.USUARIO
    WHERE Activo = 1 AND Rol = N'Administrador' AND Contrasena IS NOT NULL) THEN 1 ELSE 0 END AS BIT);");
    }

    public async Task<SesionUsuario> IniciarSesionAsync(string correo, string contrasena)
    {
        correo = correo.Trim().ToLowerInvariant();
        await using var cn = Conexion();
        var u = await cn.QuerySingleOrDefaultAsync<(string Usuario, string Rol, string? Contrasena, bool Confirmado, string? Nombre)?>(@"
SELECT Usuario, Rol, Contrasena, Confirmado, Nombre FROM dbo.USUARIO WHERE Usuario = @correo AND Activo = 1;", new { correo });
        if (u is not { } x || !Contrasenas.Verificar(contrasena, x.Contrasena))
            throw new InvalidOperationException("Correo o contraseña incorrectos.");
        if (!x.Confirmado)
            throw new CuentaSinConfirmar(x.Usuario);
        usuarioActual = x.Usuario;
        return new SesionUsuario(x.Usuario, Roles.Leer(x.Rol), x.Nombre);
    }

    public void CerrarSesion() => usuarioActual = null;

    public async Task<SesionUsuario?> RestaurarSesionAsync(string correo)
    {
        correo = correo.Trim().ToLowerInvariant();
        await using var cn = Conexion();
        var u = await cn.QuerySingleOrDefaultAsync<(string Usuario, string Rol, string? Nombre)?>(
            "SELECT Usuario, Rol, Nombre FROM dbo.USUARIO WHERE Usuario = @correo AND Activo = 1 AND Confirmado = 1 AND Contrasena IS NOT NULL;", new { correo });
        if (u is not { } x) return null;
        usuarioActual = x.Usuario;
        return new SesionUsuario(x.Usuario, Roles.Leer(x.Rol), x.Nombre);
    }

    // Solo funciona si todavía no hay ningún Administrador con contraseña (primera vez que se abre la app).
    public Task CrearPrimerAdministradorAsync(string correo, string contrasena) => EnTransaccion(async (cn, tx) =>
    {
        correo = Correo(correo);
        Contrasenas.Validar(contrasena);
        var hay = await cn.ExecuteScalarAsync<int>(@"
SELECT COUNT(*) FROM dbo.USUARIO WITH (UPDLOCK, HOLDLOCK)
WHERE Activo = 1 AND Rol = N'Administrador' AND Contrasena IS NOT NULL;", transaction: tx);
        if (hay > 0) throw new InvalidOperationException("Ya hay un Administrador. Pídele que te dé acceso.");
        await cn.ExecuteAsync(@"
MERGE dbo.USUARIO AS u
USING (SELECT @correo AS Usuario) AS n ON u.Usuario = n.Usuario
WHEN MATCHED THEN UPDATE SET Rol = N'Administrador', Activo = 1, Confirmado = 1, Contrasena = @huella
WHEN NOT MATCHED THEN INSERT (Usuario, Rol, Contrasena) VALUES (@correo, N'Administrador', @huella);",
            new { correo, huella = Contrasenas.Huella(contrasena) }, tx);
        usuarioActual = correo;
        await RegistrarAsync(cn, tx, null, $"Usuario: {correo}", new[] { new Cambio("Creó primer administrador", null, "Rol", null, "Administrador") });
    });

    public async Task<List<UsuarioRol>> UsuariosAsync()
    {
        await using var cn = Conexion();
        var filas = await cn.QueryAsync<(string Usuario, string Rol, string? Nombre, bool Confirmado, DateTime Alta)>(
            "SELECT Usuario, Rol, Nombre, Confirmado, Fecha_Alta FROM dbo.USUARIO WHERE Activo = 1 AND Contrasena IS NOT NULL;");
        return filas.Select(f => new UsuarioRol(f.Usuario, Roles.Leer(f.Rol), f.Nombre, f.Confirmado, f.Alta))
            .OrderByDescending(u => u.Rol).ThenBy(u => u.Usuario, StringComparer.OrdinalIgnoreCase).ToList();
    }

    // Cambia el rol. Rol.SinAcceso le quita el acceso (la fila se queda: la bitácora apunta a ella).
    public Task CambiarRolAsync(string correo, Rol rol) => EnTransaccion(async (cn, tx) =>
    {
        if (string.Equals(correo, usuarioActual, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("No puedes cambiar tu propio rol ni quitarte el acceso.");
        var antes = await RolDeAsync(cn, tx, correo);
        if (antes == rol) return;
        if (rol == Rol.SinAcceso)
            await cn.ExecuteAsync("UPDATE dbo.USUARIO SET Activo = 0 WHERE Usuario = @correo;", new { correo }, tx);
        else
            await cn.ExecuteAsync("UPDATE dbo.USUARIO SET Rol = @rol WHERE Usuario = @correo;", new { correo, rol = Roles.Valor(rol) }, tx);
        await RegistrarAsync(cn, tx, null, $"Usuario: {correo}", new[]
        {
            new Cambio(rol == Rol.SinAcceso ? "Quitó acceso" : "Cambió rol", null, "Rol",
                       antes == Rol.SinAcceso ? null : Roles.Texto(antes), rol == Rol.SinAcceso ? null : Roles.Texto(rol))
        });
    });

    public Task CambiarMiContrasenaAsync(string actual, string nueva) => EnTransaccion(async (cn, tx) =>
    {
        if (usuarioActual is null) throw new InvalidOperationException("Inicia sesión primero.");
        Contrasenas.Validar(nueva);
        if (actual == nueva) throw new InvalidOperationException("La contraseña nueva debe ser distinta a la actual.");
        var guardada = await cn.QuerySingleOrDefaultAsync<string?>(
            "SELECT Contrasena FROM dbo.USUARIO WHERE Usuario = @usuarioActual AND Activo = 1;", new { usuarioActual }, tx);
        if (!Contrasenas.Verificar(actual, guardada)) throw new InvalidOperationException("La contraseña actual no es correcta.");
        await cn.ExecuteAsync("UPDATE dbo.USUARIO SET Contrasena = @h WHERE Usuario = @usuarioActual;",
            new { usuarioActual, h = Contrasenas.Huella(nueva) }, tx);
    });

    private static async Task<Rol> RolDeAsync(Microsoft.Data.SqlClient.SqlConnection cn, System.Data.IDbTransaction tx, string correo)
    {
        var r = await cn.QuerySingleOrDefaultAsync<string?>(
            "SELECT Rol FROM dbo.USUARIO WHERE Usuario = @correo AND Activo = 1 AND Contrasena IS NOT NULL;", new { correo }, tx);
        return Roles.Leer(r);
    }
}
