using System.Security.Cryptography;

namespace TrackIN.Utilidades;

// Contraseñas: en la base solo se guarda su huella (PBKDF2-SHA256 con sal aleatoria), nunca el texto.
// Formato guardado: pbkdf2$iteraciones$sal$huella (sal y huella en Base64).
public static class Contrasenas
{
    public const int Minimo = 8;
    private const int Iteraciones = 100_000;

    public static string Huella(string contrasena)
    {
        var sal = RandomNumberGenerator.GetBytes(16);
        var h = Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, Iteraciones, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2${Iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(h)}";
    }

    public static bool Verificar(string contrasena, string? guardada)
    {
        var p = guardada?.Split('$');
        if (p is not { Length: 4 } || p[0] != "pbkdf2" || !int.TryParse(p[1], out var it)) return false;
        try
        {
            var esperada = Convert.FromBase64String(p[3]);
            var h = Rfc2898DeriveBytes.Pbkdf2(contrasena, Convert.FromBase64String(p[2]), it, HashAlgorithmName.SHA256, esperada.Length);
            return CryptographicOperations.FixedTimeEquals(h, esperada);
        }
        catch (FormatException) { return false; }
    }

    public static void Validar(string? contrasena)
    {
        if (string.IsNullOrEmpty(contrasena) || contrasena.Length < Minimo)
            throw new InvalidOperationException($"La contraseña debe tener al menos {Minimo} caracteres.");
    }
}
