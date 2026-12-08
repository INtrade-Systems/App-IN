using System.Security.Cryptography;
using Dapper;
using TrackIN.Utilidades;

namespace TrackIN.Datos;

// Registro de nuevos usuarios: se dan de alta solos como Consulta y quedan sin confirmar
// hasta que habilitan su cuenta con el botón del correo (o escriben el código que trae).
public sealed partial class DatosSql
{
    private static readonly TimeSpan VigenciaCodigo = TimeSpan.FromHours(24);
    private const string Alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // sin 0/O ni 1/I para que no se confundan

    // Regresa el código para el correo (solo se guarda su huella).
    public async Task<string> RegistrarseAsync(string nombre, string correo, string contrasena)
    {
        nombre = string.Join(' ', (nombre ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (nombre.Length < 3 || !nombre.Contains(' '))
            throw new InvalidOperationException("Escribe tu nombre y apellido.");
        if (nombre.Length > 150) throw new InvalidOperationException("El nombre es demasiado largo.");
        Contrasenas.Validar(contrasena);
        var codigo = NuevoCodigo();
        await EnTransaccion(async (cn, tx) =>
        {
            correo = Correo(correo);
            var u = await cn.QuerySingleOrDefaultAsync<(bool Activo, bool Confirmado)?>(
                "SELECT Activo, Confirmado FROM dbo.USUARIO WITH (UPDLOCK) WHERE Usuario = @correo;", new { correo }, tx);
            if (u is { Activo: true, Confirmado: true }) throw new InvalidOperationException("Ese correo ya tiene cuenta. Inicia sesión.");
            if (u is { Activo: false }) throw new InvalidOperationException("Ese correo no tiene acceso. Pide al Administrador que lo active.");
            var p = new { correo, nombre, h = Contrasenas.Huella(contrasena), c = Contrasenas.Huella(codigo), vence = DateTime.Now.Add(VigenciaCodigo) };
            if (u is null)
                await cn.ExecuteAsync(@"
INSERT INTO dbo.USUARIO (Usuario, Nombre, Rol, Contrasena, Confirmado, Codigo_Confirmacion, Codigo_Vence)
VALUES (@correo, @nombre, N'Consulta', @h, 0, @c, @vence);", p, tx);
            else   // se registró antes y no confirmó: se actualizan sus datos y el código
                await cn.ExecuteAsync(@"
UPDATE dbo.USUARIO SET Nombre = @nombre, Contrasena = @h, Codigo_Confirmacion = @c, Codigo_Vence = @vence
WHERE Usuario = @correo;", p, tx);
            await RegistrarAsync(cn, tx, null, $"Usuario: {correo}", new[] { new Cambio("Se registró", null, "Rol", null, Roles.Texto(Rol.Consulta)) }, correo);
        });
        return codigo;
    }

    // Nuevo código para quien no ha confirmado (botón "Reenviar correo").
    public async Task<(string Nombre, string Codigo)> NuevoCodigoAsync(string correo)
    {
        var codigo = NuevoCodigo();
        string? nombre = null;
        await EnTransaccion(async (cn, tx) =>
        {
            correo = correo.Trim().ToLowerInvariant();
            nombre = await cn.QuerySingleOrDefaultAsync<string?>(
                "SELECT ISNULL(Nombre, Usuario) FROM dbo.USUARIO WHERE Usuario = @correo AND Activo = 1 AND Confirmado = 0;", new { correo }, tx)
                ?? throw new InvalidOperationException("Esa cuenta ya está habilitada o no existe.");
            await cn.ExecuteAsync("UPDATE dbo.USUARIO SET Codigo_Confirmacion = @c, Codigo_Vence = @vence WHERE Usuario = @correo;",
                new { correo, c = Contrasenas.Huella(codigo), vence = DateTime.Now.Add(VigenciaCodigo) }, tx);
        });
        return (nombre!, codigo);
    }

    // true si quedó habilitada (o ya lo estaba).
    public async Task<bool> ConfirmarCuentaAsync(string correo, string codigo)
    {
        correo = (correo ?? "").Trim().ToLowerInvariant();
        codigo = new string((codigo ?? "").ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        var ok = false;
        await EnTransaccion(async (cn, tx) =>
        {
            var u = await cn.QuerySingleOrDefaultAsync<(bool Confirmado, string? Huella, DateTime? Vence)?>(
                "SELECT Confirmado, Codigo_Confirmacion, Codigo_Vence FROM dbo.USUARIO WITH (UPDLOCK) WHERE Usuario = @correo AND Activo = 1;",
                new { correo }, tx);
            if (u is null) return;
            if (u.Value.Confirmado) { ok = true; return; }
            if (u.Value.Vence < DateTime.Now || !Contrasenas.Verificar(codigo, u.Value.Huella)) return;
            await cn.ExecuteAsync(
                "UPDATE dbo.USUARIO SET Confirmado = 1, Codigo_Confirmacion = NULL, Codigo_Vence = NULL WHERE Usuario = @correo;", new { correo }, tx);
            await RegistrarAsync(cn, tx, null, $"Usuario: {correo}", new[] { new Cambio("Habilitó su cuenta") }, correo);
            ok = true;
        });
        return ok;
    }

    public async Task<bool> CuentaConfirmadaAsync(string correo)
    {
        await using var cn = Conexion();
        return await cn.ExecuteScalarAsync<bool>(
            "SELECT CAST(ISNULL((SELECT Confirmado FROM dbo.USUARIO WHERE Usuario = @correo AND Activo = 1), 0) AS BIT);",
            new { correo = correo.Trim().ToLowerInvariant() });
    }

    private static string NuevoCodigo() =>
        string.Concat(Enumerable.Range(0, 8).Select(_ => Alfabeto[RandomNumberGenerator.GetInt32(Alfabeto.Length)]));
}

public sealed partial class DatosSql
{
    // El Administrador edita nombre, correo y rol de una cuenta. Si cambia el correo, su historial
    // (bitácora y liberaciones) pasa al correo nuevo. A sí mismo solo puede cambiarse el nombre.
    public Task EditarUsuarioAsync(string correo, string nuevoCorreo, string? nombre, Rol rol) => EnTransaccion(async (cn, tx) =>
    {
        await ExigirRolAsync(cn, tx, Rol.Administrador);
        correo = correo.Trim().ToLowerInvariant();
        var yo = string.Equals(correo, usuarioActual, StringComparison.OrdinalIgnoreCase);
        nombre = string.IsNullOrWhiteSpace(nombre) ? null : string.Join(' ', nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (nombre?.Length > 150) throw new InvalidOperationException("El nombre es demasiado largo.");
        if (rol == Rol.SinAcceso) throw new InvalidOperationException("Elige un rol.");

        var antes = await cn.QuerySingleOrDefaultAsync<(string? Nombre, string Rol)?>(
            "SELECT Nombre, Rol FROM dbo.USUARIO WITH (UPDLOCK) WHERE Usuario = @correo AND Activo = 1;", new { correo }, tx)
            ?? throw new InvalidOperationException("Ese usuario ya no tiene acceso.");
        var rolAntes = Roles.Leer(antes.Rol);
        var cambios = new List<Cambio>();

        var nuevo = Correo(nuevoCorreo);
        if (nuevo != correo)
        {
            if (yo) throw new InvalidOperationException("Tu propio correo no lo puedes cambiar aquí: pídeselo a otro Administrador.");
            if (await cn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.USUARIO WHERE Usuario = @nuevo;", new { nuevo }, tx) > 0)
                throw new InvalidOperationException($"Ya existe una cuenta con {nuevo}.");
            // Las llaves foráneas no cambian solas: se copia la cuenta, se mueve su historial y se borra la vieja.
            await cn.ExecuteAsync(@"
INSERT INTO dbo.USUARIO (Usuario, Rol, Activo, Fecha_Alta, Contrasena, Nombre, Confirmado, Codigo_Confirmacion, Codigo_Vence)
SELECT @nuevo, Rol, Activo, Fecha_Alta, Contrasena, Nombre, Confirmado, Codigo_Confirmacion, Codigo_Vence
FROM dbo.USUARIO WHERE Usuario = @correo;
UPDATE dbo.BITACORA_CAMBIOS SET Usuario = @nuevo WHERE Usuario = @correo;
UPDATE dbo.LIBERACION_DOCUMENTO SET Usuario = @nuevo WHERE Usuario = @correo;
UPDATE dbo.RESPONSABLE_PASO SET Usuario = @nuevo WHERE Usuario = @correo;
UPDATE dbo.DOCUMENTO_MAESTRO SET Autor = @nuevo WHERE Autor = @correo;
UPDATE dbo.EVIDENCIA_DIFUSION SET Usuario = @nuevo WHERE Usuario = @correo;
UPDATE dbo.CONFIGURACION_APP SET Usuario = @nuevo WHERE Usuario = @correo;
UPDATE dbo.AVISO_CORREO SET Usuario = @nuevo WHERE Usuario = @correo;
DELETE FROM dbo.USUARIO WHERE Usuario = @correo;", new { correo, nuevo }, tx);
            cambios.Add(new Cambio("Cambió correo", null, "Correo", correo, nuevo));
            correo = nuevo;
        }
        if (V(antes.Nombre) != nombre)
        {
            await cn.ExecuteAsync("UPDATE dbo.USUARIO SET Nombre = @nombre WHERE Usuario = @correo;", new { correo, nombre }, tx);
            cambios.Add(new Cambio("Cambió nombre", null, "Nombre", V(antes.Nombre), nombre));
        }
        if (rol != rolAntes)
        {
            if (yo) throw new InvalidOperationException("No puedes cambiar tu propio rol.");
            await cn.ExecuteAsync("UPDATE dbo.USUARIO SET Rol = @rol WHERE Usuario = @correo;", new { correo, rol = Roles.Valor(rol) }, tx);
            cambios.Add(new Cambio("Cambió rol", null, "Rol", Roles.Texto(rolAntes), Roles.Texto(rol)));
        }
        if (cambios.Count > 0) await RegistrarAsync(cn, tx, null, $"Usuario: {correo}", cambios);
    });
}
