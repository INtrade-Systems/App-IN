using Dapper;
using TrackIN.Utilidades;

namespace TrackIN.Datos;

// "¿Olvidaste tu contraseña?": la persona pide un código, le llega por correo y con él elige una contraseña nueva.
// El código usa las mismas columnas que la confirmación del registro (Codigo_Confirmacion / Codigo_Vence):
// solo se guarda su huella y vence en 30 minutos. Una cuenta ya confirmada no usa esas columnas para nada más.
public sealed partial class DatosSql
{
    private static readonly TimeSpan VigenciaRestablecer = TimeSpan.FromMinutes(30);

    // Si el correo tiene una cuenta activa y habilitada, guarda un código nuevo y regresa (nombre, código) para mandarlo.
    // Si no, regresa null; la pantalla responde igual en los dos casos para no revelar qué correos tienen cuenta.
    public async Task<(string Nombre, string Codigo)?> SolicitarRestablecerAsync(string correo)
    {
        correo = Correo(correo);
        var codigo = NuevoCodigo();
        string? nombre = null;
        await EnTransaccion(async (cn, tx) =>
        {
            nombre = await cn.QuerySingleOrDefaultAsync<string?>(@"
SELECT ISNULL(Nombre, Usuario) FROM dbo.USUARIO WITH (UPDLOCK)
WHERE Usuario = @correo AND Activo = 1 AND Confirmado = 1 AND Contrasena IS NOT NULL;", new { correo }, tx);
            if (nombre is null) return;
            await cn.ExecuteAsync("UPDATE dbo.USUARIO SET Codigo_Confirmacion = @c, Codigo_Vence = @vence WHERE Usuario = @correo;",
                new { correo, c = Contrasenas.Huella(codigo), vence = DateTime.Now.Add(VigenciaRestablecer) }, tx);
        });
        return nombre is null ? null : (nombre, codigo);
    }

    // true si el código es el último que se mandó a ese correo y no ha vencido (no lo gasta).
    public async Task<bool> CodigoRestablecerValidoAsync(string correo, string codigo)
    {
        correo = (correo ?? "").Trim().ToLowerInvariant();
        codigo = LimpiarCodigo(codigo);
        await using var cn = Conexion();
        var u = await cn.QuerySingleOrDefaultAsync<(string? Huella, DateTime? Vence)?>(@"
SELECT Codigo_Confirmacion, Codigo_Vence FROM dbo.USUARIO
WHERE Usuario = @correo AND Activo = 1 AND Confirmado = 1;", new { correo });
        return u is { } x && x.Vence >= DateTime.Now && Contrasenas.Verificar(codigo, x.Huella);
    }

    // Cambia la contraseña con el código del correo, borra el código (ya no sirve otra vez) y lo anota en la bitácora.
    public Task RestablecerContrasenaAsync(string correo, string codigo, string nueva) => EnTransaccion(async (cn, tx) =>
    {
        correo = (correo ?? "").Trim().ToLowerInvariant();
        codigo = LimpiarCodigo(codigo);
        Contrasenas.Validar(nueva);
        var u = await cn.QuerySingleOrDefaultAsync<(string? Huella, DateTime? Vence)?>(@"
SELECT Codigo_Confirmacion, Codigo_Vence FROM dbo.USUARIO WITH (UPDLOCK)
WHERE Usuario = @correo AND Activo = 1 AND Confirmado = 1;", new { correo }, tx);
        if (u is not { } x || x.Vence < DateTime.Now || !Contrasenas.Verificar(codigo, x.Huella))
            throw new InvalidOperationException("El código no es correcto o ya venció. Pide uno nuevo.");
        await cn.ExecuteAsync(@"
UPDATE dbo.USUARIO SET Contrasena = @h, Codigo_Confirmacion = NULL, Codigo_Vence = NULL
WHERE Usuario = @correo;", new { correo, h = Contrasenas.Huella(nueva) }, tx);
        await RegistrarAsync(cn, tx, null, $"Usuario: {correo}", new[] { new Cambio("Restableció su contraseña") }, correo);
    });

    // Acepta el código con o sin guion y en minúsculas.
    private static string LimpiarCodigo(string? codigo) =>
        new string((codigo ?? "").ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
}
