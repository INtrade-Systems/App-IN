using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace TrackIN.Servicios;

// Abre archivos desde la app: el PDF de la norma o del documento (en la página exacta),
// o el buscador de archivos de Windows si no hay ruta guardada.
public sealed class BuscadorArchivos
{
    // Abre el buscador de archivos y, si el usuario elige uno, lo abre con su programa predeterminado.
    public void Abrir(string? clausula)
    {
        var archivo = Elegir(string.IsNullOrWhiteSpace(clausula)
            ? "Selecciona un archivo"
            : $"Cláusula {clausula} - selecciona un archivo");
        if (archivo is not null)
            Process.Start(new ProcessStartInfo(archivo) { UseShellExecute = true });
    }

    // Muestra el buscador y regresa la ruta como "file:///..." (como se guarda en la base), o null si se cancela.
    public string? ElegirPdf(string titulo)
    {
        var archivo = Elegir(titulo);
        return archivo is null ? null : new Uri(archivo).AbsoluteUri;
    }

    // Abre un PDF guardado en la base ("file:///C:/...pdf") en la página indicada.
    // Regresa false si la ruta no existe (para que la pantalla avise o abra el buscador).
    public bool AbrirPdf(string? ruta, int? pagina)
    {
        if (string.IsNullOrWhiteSpace(ruta) || !Uri.TryCreate(ruta, UriKind.Absolute, out var uri) || !uri.IsFile)
            return false;
        if (!File.Exists(uri.LocalPath))
            return false;

        // Los PDF se abren en el navegador predeterminado (Brave, Chrome, Edge, Firefox...), en la página indicada.
        // Si el navegador ya está abierto, sale como pestaña nueva en esa misma ventana.
        if (Path.GetExtension(uri.LocalPath).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            var url = pagina is > 0 ? $"{uri.AbsoluteUri}#page={pagina}" : uri.AbsoluteUri;
            if (AbrirEnNavegador(url)) return true;
        }

        // Cualquier otro archivo (Word, Excel...) se abre con su programa.
        Process.Start(new ProcessStartInfo(uri.LocalPath) { UseShellExecute = true });
        return true;
    }

    // Lee del registro de Windows cuál es el navegador predeterminado y le pasa la dirección.
    // Los navegadores, cuando ya están abiertos, la reciben como pestaña nueva (no como otra ventana).
    private static bool AbrirEnNavegador(string url)
    {
        try
        {
            const string asociaciones = @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\";
            using var eleccion = Registry.CurrentUser.OpenSubKey(asociaciones + @"https\UserChoice")
                                 ?? Registry.CurrentUser.OpenSubKey(asociaciones + @"http\UserChoice");
            var progId = eleccion?.GetValue("ProgId") as string;
            if (string.IsNullOrWhiteSpace(progId)) return false;

            using var clave = Registry.ClassesRoot.OpenSubKey(progId + @"\shell\open\command");
            var comando = (clave?.GetValue("") as string)?.Trim();
            if (string.IsNullOrWhiteSpace(comando)) return false;

            // Ej.: "C:\...\brave.exe" --single-argument %1  ->  programa + argumentos
            string programa, argumentos;
            if (comando.StartsWith('"'))
            {
                var fin = comando.IndexOf('"', 1);
                programa = comando[1..fin];
                argumentos = comando[(fin + 1)..].Trim();
            }
            else
            {
                var espacio = comando.IndexOf(' ');
                programa = espacio < 0 ? comando : comando[..espacio];
                argumentos = espacio < 0 ? "" : comando[(espacio + 1)..].Trim();
            }
            if (!File.Exists(programa)) return false;

            argumentos = argumentos.Contains("%1") ? argumentos.Replace("%1", url) : $"{argumentos} \"{url}\"".Trim();
            Process.Start(new ProcessStartInfo(programa, argumentos) { UseShellExecute = false });
            return true;
        }
        catch { return false; }   // si algo falla, se abre con el programa predeterminado de Windows
    }

    private static string? Elegir(string titulo) =>
        Application.Current.Dispatcher.Invoke(() =>
        {
            var dialogo = new OpenFileDialog
            {
                Title = titulo,
                Filter = "Todos los archivos (*.*)|*.*"
            };
            return dialogo.ShowDialog() == true ? dialogo.FileName : null;
        });
}
