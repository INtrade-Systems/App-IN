using System.Windows;

namespace TrackIN;

public partial class App : Application
{
    public App()
    {
        // Si algo falla, mostrar el error en una ventana en lugar de cerrarse sin avisar.
        DispatcherUnhandledException += (s, e) =>
        {
            MessageBox.Show(e.Exception.ToString(), "Error en TrackIN");
            e.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show(e.ExceptionObject.ToString(), "Error en TrackIN");
    }
}
