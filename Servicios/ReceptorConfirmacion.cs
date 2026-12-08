using System.Net;
using Microsoft.Extensions.DependencyInjection;
using TrackIN.Datos;

namespace TrackIN.Servicios;

// Recibe el clic de los botones del correo ("Habilitar mi cuenta" y "Elegir contraseña nueva"; ver Program.cs)
// y avisa a la pantalla de quien está esperando, aunque esa persona esté en otra computadora.
public sealed class ReceptorConfirmacion(IServiceScopeFactory alcance)
{
    public event Action<string>? Confirmada;             // correo habilitado
    public event Action<string, string>? Restablecer;    // (correo, código) válido para elegir contraseña nueva

    // Habilita la cuenta y regresa la página que ve la persona al dar clic en el correo.
    public async Task<string> ConfirmarAsync(string correo, string codigo)
    {
        await using var uno = alcance.CreateAsyncScope();
        var ok = await uno.ServiceProvider.GetRequiredService<ITrackInDatos>().ConfirmarCuentaAsync(correo, codigo);
        if (ok) Confirmada?.Invoke(correo.Trim().ToLowerInvariant());
        return Pagina(ok,
            ok ? "¡Tu cuenta está habilitada!" : "No se pudo habilitar la cuenta",
            ok ? "Regresa a TrackIN: tu cuenta se cargará en un momento."
               : "El enlace ya venció o no es válido. En TrackIN pide que te reenvíen el correo.");
    }

    // Revisa el código sin gastarlo; la contraseña nueva se elige en TrackIN.
    public async Task<string> RestablecerAsync(string correo, string codigo)
    {
        correo = correo.Trim().ToLowerInvariant();
        await using var uno = alcance.CreateAsyncScope();
        var ok = await uno.ServiceProvider.GetRequiredService<ITrackInDatos>().CodigoRestablecerValidoAsync(correo, codigo);
        if (ok) Restablecer?.Invoke(correo, codigo);
        return Pagina(ok,
            ok ? "Código confirmado" : "El enlace ya no sirve",
            ok ? "Regresa a TrackIN: ya puedes escribir tu contraseña nueva."
               : "Venció o ya se usó. En TrackIN pide otro con «¿Olvidaste tu contraseña?».");
    }

    private static string Pagina(bool ok, string titulo, string texto) => $$"""
<!doctype html><html lang="es"><head><meta charset="utf-8"><title>TrackIN</title></head>
<body style="margin:0;min-height:100vh;display:grid;place-items:center;background:#f6f8fc;font-family:Segoe UI,Arial,sans-serif;color:#15233d">
<div style="background:#fff;border:1px solid #e2e8f2;border-radius:16px;padding:36px 40px;max-width:440px;text-align:center;box-shadow:0 18px 44px rgba(11,58,140,.12)">
<div style="font-size:52px">{{(ok ? "✅" : "⚠️")}}</div>
<h1 style="font-size:22px;margin:12px 0 8px">{{WebUtility.HtmlEncode(titulo)}}</h1>
<p style="color:#3b4a63;line-height:1.5;margin:0">{{WebUtility.HtmlEncode(texto)}}</p>
<p style="margin-top:22px;font-weight:800;font-size:18px">Track<span style="color:#ff6900">IN</span></p></div></body></html>
""";
}
