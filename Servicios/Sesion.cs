using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using TrackIN.Datos;
using TrackIN.Utilidades;

namespace TrackIN.Servicios;

// Quién inició sesión y qué puede hacer.
//   Consulta      -> solo ver
//   Editor        -> ver, crear y editar
//   Administrador -> además eliminar documentos, cambiar códigos y administrar usuarios
public sealed class Sesion(ProtectedLocalStorage almacen)
{
    // La sesión se guarda en el navegador, cifrada y firmada por el servidor, para no volver a escribir la contraseña al recargar.
    private const string Clave = "sesion";
    private static readonly TimeSpan Vigencia = TimeSpan.FromHours(12);
    public bool Restaurada { get; private set; }   // ya se intentó recuperar la sesión guardada en este navegador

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
        _ = Guardar($"{s.Correo}|{DateTime.UtcNow.ToBinary()}");
        Cambio?.Invoke();
    }

    // Al abrir o recargar la página: recupera la sesión si sigue vigente y la cuenta sigue activa.
    public async Task RestaurarAsync(ITrackInDatos datos)
    {
        if (Restaurada) return;
        try
        {
            var guardado = await almacen.GetAsync<string>(Clave);
            var partes = guardado.Success ? (guardado.Value ?? "").Split('|') : [];
            if (partes.Length == 2 && long.TryParse(partes[1], out var cuando)
                && DateTime.UtcNow - DateTime.FromBinary(cuando) < Vigencia
                && await datos.RestaurarSesionAsync(partes[0]) is { } s)
                (Usuario, Rol, NombreCompleto) = (s.Correo, s.Rol, s.Nombre);
        }
        catch { /* sin sesión guardada: se pide iniciar sesión */ }
        Restaurada = true;
        Cambio?.Invoke();
    }

    private async Task Guardar(string valor)
    {
        try { await almacen.SetAsync(Clave, valor); } catch { }
    }

    public void Cerrar(ITrackInDatos datos)
    {
        datos.CerrarSesion();
        _ = almacen.DeleteAsync(Clave).AsTask().ContinueWith(_ => { });
        (Usuario, Rol, NombreCompleto) = ("", Rol.SinAcceso, null);
        Cambio?.Invoke();
    }
}
