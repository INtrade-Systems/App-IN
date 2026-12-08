using TrackIN.Datos;

namespace TrackIN.Servicios;

// Avisos por correo de la liberación. Usa lo mismo que "Mis pendientes" (Datos/Pendientes.cs):
//   "Te toca"    : el paso que sigue le toca a la persona (titular, suplente o, en la difusión, el autor).
//   "Por vencer" : el plazo está cerca (naranja en Mis pendientes).
//   "Vencido"    : el plazo ya pasó (rojo en Mis pendientes).
// Cada aviso se manda una sola vez (tabla AVISO_CORREO). Nada se manda si el interruptor de la pantalla
// Usuarios y roles está apagado o si la cuenta de correo no está configurada en appsettings.json.
// Se revisa solo cada cierto tiempo (RevisorAvisos), al abrir Inicio y justo después de marcar un paso.
public sealed class AvisosCorreo(IServiceScopeFactory alcance)
{
    public delegate Task Enviador(string correo, string nombre, string asunto, string intro, string documento, string detalle, string? color);

    public Enviador Enviar { get; set; } = Correo.EnviarAvisoAsync;          // las pruebas lo cambian para no mandar correos
    public Func<bool> CorreoConfigurado { get; set; } = () => Correo.Configurado;
    public TimeSpan Cada { get; set; } = TimeSpan.FromMinutes(30);            // revisión general como máximo cada 30 min
    public string? UltimoError { get; private set; }
    public DateTime? UltimoErrorFecha { get; private set; }

    private readonly SemaphoreSlim uno = new(1, 1);
    private DateTime ultimaRevision = DateTime.MinValue;

    // Revisa y manda lo que falte. codigo = solo ese documento (después de marcar un paso; no espera los 30 min).
    // Regresa cuántos correos se mandaron. Nunca lanza error: lo deja en UltimoError.
    public async Task<int> RevisarAsync(int? codigo = null)
    {
        if (codigo is null && DateTime.Now - ultimaRevision < Cada) return 0;
        await uno.WaitAsync();
        try
        {
            await using var servicios = alcance.CreateAsyncScope();
            var datos = servicios.ServiceProvider.GetRequiredService<ITrackInDatos>();
            if (codigo is null) ultimaRevision = DateTime.Now;
            if (!CorreoConfigurado() || !await datos.AvisosCorreoEncendidosAsync()) return 0;

            var tDocs = datos.HojaDocMaestroAsync();
            var tCompletos = datos.DocumentosCompletadosAsync();
            var tPasos = datos.LiberacionesAsync();
            var tResp = datos.ResponsablesAsync();
            var tUsuarios = datos.UsuariosActivosAsync();
            await Task.WhenAll(tDocs, tCompletos, tPasos, tResp, tUsuarios);
            var docs = tDocs.Result.Concat(tCompletos.Result).Where(d => codigo is null || d.Codigo == codigo).ToList();

            var enviados = 0;
            foreach (var u in tUsuarios.Result)
                foreach (var p in Pendientes.De(u.Usuario, docs, tPasos.Result, tResp.Result, DateTime.Today))
                {
                    var esPaso = LiberacionDoc.Pasos.Contains(p.Que);
                    if (esPaso) enviados += await MandarAsync(datos, u, p, AvisoCorreo.TeToca);
                    if (p.Nivel == Pendiente.Vencido) enviados += await MandarAsync(datos, u, p, AvisoCorreo.Vencido);
                    else if (p.Nivel == Pendiente.PorVencer) enviados += await MandarAsync(datos, u, p, AvisoCorreo.PorVencer);
                }
            return enviados;
        }
        catch (Exception ex) { Error(ex); return 0; }
        finally { uno.Release(); }
    }

    private async Task<int> MandarAsync(ITrackInDatos datos, UsuarioCorto u, Pendiente p, string tipo)
    {
        // "Te toca" se guarda sin fecha: si después cambia el plazo, no se repite (sí se avisan "por vencer" y "vencido").
        var id = await datos.ApartarAvisoAsync(p.Doc.Codigo, u.Usuario, tipo, p.Que, tipo == AvisoCorreo.TeToca ? null : p.Vence);
        if (id is null) return 0;   // ya se había mandado
        var nombre = string.IsNullOrWhiteSpace(u.Nombre) ? u.Usuario : u.Nombre!;
        var documento = $"{p.Doc.Codigo} · {p.Doc.Documento}";
        var vence = p.Vence is { } v ? " · " + Pendientes.TextoVence(v, DateTime.Today) : "";
        var (asunto, intro, color) = tipo switch
        {
            AvisoCorreo.TeToca => ($"TrackIN: te toca «{p.Que}» · {documento}",
                                   $"En la liberación de este documento sigue «{p.Que}» y te toca marcarlo. {LiberacionDoc.QueEs.GetValueOrDefault(p.Que)}",
                                   (string?)null),
            AvisoCorreo.PorVencer => ($"TrackIN: «{p.Que}» por vencer · {documento}",
                                      "Se acerca la fecha límite de uno de tus pendientes.", "#ff6900"),
            _ => ($"TrackIN: «{p.Que}» vencido · {documento}",
                  "Ya pasó la fecha límite de uno de tus pendientes.", "#d23a2f"),
        };
        try
        {
            await Enviar(u.Usuario, nombre, asunto, intro, documento, p.Detalle + vence, color);
            return 1;
        }
        catch (Exception ex)
        {
            Error(ex);
            try { await datos.AnularAvisoAsync(id.Value); } catch { }   // se vuelve a intentar en la próxima revisión
            return 0;
        }
    }

    private void Error(Exception ex)
    {
        UltimoError = ex.GetBaseException() is InvalidOperationException io ? io.Message : ex.Message;
        UltimoErrorFecha = DateTime.Now;
    }
}
