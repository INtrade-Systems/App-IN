using System.IO;
using System.Net;
using System.Net.Mail;
using TrackIN.Datos;

namespace TrackIN.Servicios;

// Correo de confirmación de cuenta. Los datos del servidor de correo van en appsettings.json:
//   CorreoServidor, CorreoPuerto, CorreoUsuario, CorreoContrasena, CorreoRemitente
// Outlook / Microsoft 365: smtp.office365.com, puerto 587, con una cuenta de la empresa que tenga permitido
// el envío desde aplicaciones (SMTP AUTH). Sin cuenta configurada no se puede registrar a nadie.
public static class Correo
{
    public static bool Configurado => Configuracion.Valor("CorreoServidor") is not null && Configuracion.Valor("CorreoUsuario") is not null;
    // Dirección con la que se entra a TrackIN desde la red de la empresa (va dentro de los botones de los correos).
    public static string Direccion => (Configuracion.Valor("DireccionPublica") ?? "http://localhost:5000").TrimEnd('/');

    public static string Enlace(string correo, string codigo) =>
        $"{Direccion}/confirmar?c={Uri.EscapeDataString(correo)}&k={Uri.EscapeDataString(codigo)}";

    public static string EnlaceRestablecer(string correo, string codigo) =>
        $"{Direccion}/restablecer?c={Uri.EscapeDataString(correo)}&k={Uri.EscapeDataString(codigo)}";

    public static Task EnviarConfirmacionAsync(string correo, string nombre, string codigo) =>
        EnviarAsync(correo, nombre, "Habilita tu cuenta de TrackIN", Html(nombre, codigo, Enlace(correo, codigo),
            "Para terminar tu registro en TrackIN, habilita tu cuenta con este botón.", "Habilitar mi cuenta de TrackIN",
            "El código vence en 24 horas. Si tú no te registraste, ignora este correo."));

    // Correo de "¿Olvidaste tu contraseña?": botón y código para elegir una contraseña nueva.
    public static Task EnviarRestablecerAsync(string correo, string nombre, string codigo) =>
        EnviarAsync(correo, nombre, "Elige una contraseña nueva para TrackIN", Html(nombre, codigo, EnlaceRestablecer(correo, codigo),
            "Recibimos una solicitud para cambiar la contraseña de tu cuenta de TrackIN. Elige una nueva con este botón.", "Elegir contraseña nueva",
            "El código vence en 30 minutos. Si tú no lo pediste, ignora este correo: tu contraseña sigue igual."));

    // Aviso de la liberación ("te toca", "por vencer", "vencido"): texto y una ficha con el documento.
    public static Task EnviarAvisoAsync(string correo, string nombre, string asunto, string intro, string documento, string detalle, string? color = null)
    {
        string H(string s) => WebUtility.HtmlEncode(s);
        var html = $$"""
<!doctype html><html lang="es"><head><meta charset="utf-8"><title>TrackIN</title></head>
<body style="margin:0;background:#f6f8fc;font-family:Segoe UI,Arial,sans-serif;color:#15233d">
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="padding:32px 12px"><tr><td align="center">
<table role="presentation" width="520" cellpadding="0" cellspacing="0" style="max-width:520px;background:#fff;border:1px solid #e2e8f2;border-radius:16px;padding:32px">
<tr><td style="font-size:24px;font-weight:800">Track<span style="color:#ff6900">IN</span></td></tr>
<tr><td style="padding-top:18px;font-size:16px">Hola, <b>{{H(nombre)}}</b>:</td></tr>
<tr><td style="padding-top:8px;font-size:15px;line-height:1.5;color:#3b4a63">{{H(intro)}}</td></tr>
<tr><td style="padding:20px 0 6px">
  <div style="border:1px solid #e2e8f2;border-left:4px solid {{color ?? "#0960b6"}};border-radius:10px;padding:14px 16px">
    <div style="font-size:15px;font-weight:700">{{H(documento)}}</div>
    <div style="padding-top:4px;font-size:14px;color:#3b4a63">{{H(detalle)}}</div>
  </div>
</td></tr>
<tr><td style="padding-top:14px;font-size:13px;color:#66748b">Ábrelo en TrackIN, en Liberación o en "Mis pendientes" de Inicio.</td></tr>
<tr><td style="padding-top:14px;font-size:12px;color:#66748b">Aviso automático de TrackIN.</td></tr>
</table></td></tr></table></body></html>
""";
        return EnviarAsync(correo, nombre, asunto, html);
    }

    private static async Task EnviarAsync(string correo, string nombre, string asunto, string html)
    {
        if (!Configurado)
            throw new InvalidOperationException(
                "El envío de correos todavía no está configurado. Pide al Administrador que lo active (appsettings.json: CorreoUsuario y CorreoContrasena).");

        var servidor = Configuracion.Valor("CorreoServidor")!;
        var puerto = int.TryParse(Configuracion.Valor("CorreoPuerto"), out var p) ? p : 587;
        var usuario = Configuracion.Valor("CorreoUsuario");
        var remitente = Configuracion.Valor("CorreoRemitente") ?? usuario
            ?? throw new InvalidOperationException("Falta CorreoRemitente en appsettings.json.");
        using var smtp = new SmtpClient(servidor, puerto) { EnableSsl = true, DeliveryMethod = SmtpDeliveryMethod.Network };
        if (usuario is not null) smtp.Credentials = new NetworkCredential(usuario, Configuracion.Valor("CorreoContrasena"));
        using var msg = new MailMessage(new MailAddress(remitente, "TrackIN"), new MailAddress(correo, nombre))
        {
            Subject = asunto, Body = html, IsBodyHtml = true,
        };
        try { await smtp.SendMailAsync(msg); }
        catch (Exception ex)
        {
            var m = ex.ToString();
            // Respuesta del servidor (sin contraseñas) para saber exactamente qué rechazó Microsoft.
            var respuesta = (ex as SmtpException)?.Message ?? ex.GetBaseException().Message;
            var aviso =
                m.Contains("basic authentication is disabled", StringComparison.OrdinalIgnoreCase)
                    ? "Microsoft 365 ya no acepta usuario y contraseña para enviar correos (autenticación básica desactivada)."
                : m.Contains("5.7.139") || m.Contains("SmtpClientAuthentication")
                    ? "La cuenta de correo de TrackIN no tiene permitido enviar desde aplicaciones (SMTP AUTH). TI debe activarlo en Microsoft 365."
                : m.Contains("5.7.57") || m.Contains("535") || m.Contains("5.7.3")
                    ? "El usuario o la contraseña de la cuenta de correo de TrackIN no son correctos (o la cuenta usa verificación en dos pasos)."
                : "No se pudo enviar el correo.";
            throw new InvalidOperationException($"{aviso}\nRespuesta del servidor: {respuesta}", ex);
        }
    }

    private static string Html(string nombre, string codigo, string enlace, string intro, string boton, string vence)
    {
        var n = WebUtility.HtmlEncode(nombre);
        var c = WebUtility.HtmlEncode(codigo[..4] + "-" + codigo[4..]);
        var e = WebUtility.HtmlEncode(enlace);
        var i = WebUtility.HtmlEncode(intro);
        var b = WebUtility.HtmlEncode(boton);
        var v = WebUtility.HtmlEncode(vence);
        return $$"""
<!doctype html><html lang="es"><head><meta charset="utf-8"><title>TrackIN</title></head>
<body style="margin:0;background:#f6f8fc;font-family:Segoe UI,Arial,sans-serif;color:#15233d">
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="padding:32px 12px"><tr><td align="center">
<table role="presentation" width="520" cellpadding="0" cellspacing="0" style="max-width:520px;background:#fff;border:1px solid #e2e8f2;border-radius:16px;padding:32px">
<tr><td style="font-size:24px;font-weight:800">Track<span style="color:#ff6900">IN</span></td></tr>
<tr><td style="padding-top:18px;font-size:16px">Hola, <b>{{n}}</b>:</td></tr>
<tr><td style="padding-top:8px;font-size:15px;line-height:1.5;color:#3b4a63">{{i}}</td></tr>
<tr><td align="center" style="padding:26px 0">
  <a href="{{e}}" style="background:#ff6900;color:#fff;text-decoration:none;font-weight:700;font-size:16px;padding:14px 28px;border-radius:10px;display:inline-block">{{b}}</a>
</td></tr>
<tr><td style="font-size:13px;line-height:1.5;color:#66748b">Abre este correo en la misma computadora donde tienes TrackIN abierto.
Si lo abriste en otro equipo, escribe este código en la pantalla de TrackIN:</td></tr>
<tr><td align="center" style="padding:14px 0 4px;font-size:26px;font-weight:800;letter-spacing:4px;color:#0960b6;font-family:Consolas,monospace">{{c}}</td></tr>
<tr><td style="padding-top:14px;font-size:12px;color:#66748b">{{v}}</td></tr>
</table></td></tr></table></body></html>
""";
    }
}
