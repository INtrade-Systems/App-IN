using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TrackIN.Datos;
using TrackIN.Servicios;

namespace TrackIN;

// La ventana de Windows. Solo prepara los "servicios" y aloja las pantallas Blazor.
public partial class MainWindow : Window
{
    public MainWindow()
    {
        var servicios = new ServiceCollection();
        servicios.AddWpfBlazorWebView();
#if DEBUG
        servicios.AddBlazorWebViewDeveloperTools();   // F12 para ver errores mientras programamos
#endif
        // ¿De dónde salen los datos? Cambia SOLO esta línea:
        //   DatosEjemplo -> datos de ejemplo en memoria (ahora)
        //   DatosSql     -> la base real CatalogoMaestroISO
        servicios.AddSingleton<ITrackInDatos, DatosSql>();
        servicios.AddSingleton<BuscadorArchivos>();   // abre PDFs (norma / documento) o el buscador de archivos
        servicios.AddSingleton<Avisos>();             // mensajes de 3 segundos que se desvanecen
        servicios.AddSingleton<EstadoPantallas>();    // recuerda filtros y búsquedas al regresar
        servicios.AddSingleton<AvisosCorreo>();       // avisos por correo de la liberación (interruptor en Usuarios y roles)
        servicios.AddSingleton<ReceptorConfirmacion>(); // recibe el clic del botón del correo de confirmación
        servicios.AddSingleton<Sesion>();             // usuario de Windows y su rol (Consulta / Editor / Administrador)

        Resources.Add("services", servicios.BuildServiceProvider());
        InitializeComponent();
    }
}
