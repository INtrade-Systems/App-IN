using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using TrackIN.Datos;

namespace TrackIN.Servicios;

// Recibe el clic del botón "Habilitar mi cuenta" del correo. TrackIN escucha solo en esta computadora
// (http://localhost:PUERTO/confirmar), habilita la cuenta y avisa a la pantalla de espera.
public sealed class ReceptorConfirmacion(ITrackInDatos datos) : IDisposable
{
    private TcpListener? escucha;
    private CancellationTokenSource? cancelar;

    public event Action<string>? Confirmada;   // correo habilitado
    public event Action<string, string>? Restablecer;   // (correo, código) válido para elegir contraseña nueva
    public bool Activo => escucha is not null;

    public void Iniciar()
    {
        if (escucha is not null) return;
        try
        {
            escucha = new TcpListener(IPAddress.Loopback, Correo.Puerto);
            escucha.Start();
        }
        catch (SocketException) { escucha = null; return; }   // puerto ocupado: queda la opción de escribir el código
        cancelar = new CancellationTokenSource();
        _ = Task.Run(() => AtenderAsync(cancelar.Token));
    }

    private async Task AtenderAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient cliente;
            try { cliente = await escucha!.AcceptTcpClientAsync(ct); }
            catch { break; }
            _ = Task.Run(async () =>
            {
                using (cliente)
                {
                    try { await ResponderAsync(cliente); } catch { /* conexión cortada */ }
                }
            });
        }
    }

    private async Task ResponderAsync(TcpClient cliente)
    {
        cliente.ReceiveTimeout = 5000;
        var flujo = cliente.GetStream();
        using var lector = new StreamReader(flujo, Encoding.ASCII, false, 1024, leaveOpen: true);
        var linea = await lector.ReadLineAsync() ?? "";               // "GET /confirmar?c=...&k=... HTTP/1.1"
        var partes = linea.Split(' ');
        var ruta = partes.Length > 1 ? partes[1] : "/";

        string titulo, texto; var ok = false;
        if (partes[0] == "GET" && ruta.StartsWith("/confirmar?", StringComparison.Ordinal))
        {
            var q = System.Web.HttpUtility.ParseQueryString(ruta[(ruta.IndexOf('?') + 1)..]);
            var correo = q["c"] ?? "";
            ok = await datos.ConfirmarCuentaAsync(correo, q["k"] ?? "");
            if (ok) Confirmada?.Invoke(correo.Trim().ToLowerInvariant());
            (titulo, texto) = ok
                ? ("¡Tu cuenta está habilitada!", "Regresa a TrackIN: tu cuenta se cargará en un momento.")
                : ("No se pudo habilitar la cuenta", "El enlace ya venció o no es válido. En TrackIN pide que te reenvíen el correo.");
        }
        else if (partes[0] == "GET" && ruta.StartsWith("/restablecer?", StringComparison.Ordinal))
        {
            // Botón "Elegir contraseña nueva": se revisa el código sin gastarlo; la contraseña se elige en TrackIN.
            var q = System.Web.HttpUtility.ParseQueryString(ruta[(ruta.IndexOf('?') + 1)..]);
            var correo = (q["c"] ?? "").Trim().ToLowerInvariant();
            var codigo = q["k"] ?? "";
            ok = await datos.CodigoRestablecerValidoAsync(correo, codigo);
            if (ok) Restablecer?.Invoke(correo, codigo);
            (titulo, texto) = ok
                ? ("Código confirmado", "Regresa a TrackIN: ya puedes escribir tu contraseña nueva.")
                : ("El enlace ya no sirve", "Venció o ya se usó. En TrackIN pide otro con «¿Olvidaste tu contraseña?».");
        }
        else (titulo, texto) = ("TrackIN", "Esta dirección solo sirve para habilitar cuentas y restablecer contraseñas.");

        var html = $$"""
<!doctype html><html lang="es"><head><meta charset="utf-8"><title>TrackIN</title></head>
<body style="margin:0;min-height:100vh;display:grid;place-items:center;background:#f6f8fc;font-family:Segoe UI,Arial,sans-serif;color:#15233d">
<div style="background:#fff;border:1px solid #e2e8f2;border-radius:16px;padding:36px 40px;max-width:440px;text-align:center;box-shadow:0 18px 44px rgba(11,58,140,.12)">
<div style="font-size:52px">{{(ok ? "✅" : "⚠️")}}</div>
<h1 style="font-size:22px;margin:12px 0 8px">{{WebUtility.HtmlEncode(titulo)}}</h1>
<p style="color:#3b4a63;line-height:1.5;margin:0">{{WebUtility.HtmlEncode(texto)}}</p>
<p style="margin-top:22px;font-weight:800;font-size:18px">Track<span style="color:#ff6900">IN</span></p></div></body></html>
""";
        var cuerpo = Encoding.UTF8.GetBytes(html);
        var cabecera = Encoding.ASCII.GetBytes(
            $"HTTP/1.1 {(ok || ruta.StartsWith("/confirmar") || ruta.StartsWith("/restablecer") ? "200 OK" : "404 Not Found")}\r\nContent-Type: text/html; charset=utf-8\r\n" +
            $"Content-Length: {cuerpo.Length}\r\nConnection: close\r\nCache-Control: no-store\r\n\r\n");
        await flujo.WriteAsync(cabecera);
        await flujo.WriteAsync(cuerpo);
    }

    public void Dispose()
    {
        cancelar?.Cancel();
        escucha?.Stop();
        escucha = null;
    }
}
