using TrackIN.Datos;
using TrackIN.Utilidades;

namespace TrackIN.Servicios;

// Quién inició sesión y qué puede hacer.
//   Consulta      -> solo ver
//   Editor        -> ver, crear y editar
//   Administrador -> además eliminar documentos, cambiar códigos y administrar usuarios
public sealed class Sesion
{
    public string Usuario { get; private set; } = "";
    public Rol Rol { get; private set; }
    public bool Iniciada => Rol != Rol.SinAcceso;

    public bool PuedeEditar => Rol >= Rol.Editor;
    public bool EsAdmin => Rol == Rol.Administrador;
    public string? NombreCompleto { get; private set; }
    public string Nombre => string.IsNullOrWhiteSpace(NombreCompleto) ? Nombres.Corto(Usuario) : NombreCompleto;

    public event Action? Cambio;

    public void Iniciar(SesionUsuario s)
    {
        (Usuario, Rol, NombreCompleto) = (s.Correo, s.Rol, s.Nombre);
        Cambio?.Invoke();
    }

    public void Cerrar(ITrackInDatos datos)
    {
        datos.CerrarSesion();
        (Usuario, Rol, NombreCompleto) = ("", Rol.SinAcceso, null);
        Cambio?.Invoke();
    }
}
