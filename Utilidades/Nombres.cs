namespace TrackIN.Utilidades;

public static class Nombres
{
    // "juan.perez@intradesystem.com" -> "juan.perez";  "JOVA\dell" -> "dell"
    public static string Corto(string usuario)
    {
        var u = usuario.Contains('\\') ? usuario[(usuario.LastIndexOf('\\') + 1)..] : usuario;
        return u.Contains('@') ? u[..u.IndexOf('@')] : u;
    }
}
