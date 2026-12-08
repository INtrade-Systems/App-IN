namespace TrackIN.Servicios;

// Revisa los avisos por correo mientras el servidor esté encendido, aunque nadie tenga TrackIN abierto.
// Si el interruptor de Usuarios y roles está apagado, no manda nada.
public sealed class RevisorAvisos(AvisosCorreo avisos) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken parar)
    {
        using var reloj = new PeriodicTimer(TimeSpan.FromMinutes(10));
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(30), parar);   // deja que el servidor termine de arrancar
            do { await avisos.RevisarAsync(); } while (await reloj.WaitForNextTickAsync(parar));
        }
        catch (OperationCanceledException) { }
    }
}
