using System.Text.RegularExpressions;

namespace TrackIN.Utilidades;

// Decide el color de las etiquetas ("pills") y limpia los textos que traen emojis del Excel.
public static class Estilo
{
    private static readonly Regex EmojiInicial = new(@"^[\p{So}\p{Cs}️\s]+");
    private static readonly Regex IdsInicial =
        new(@"^\s*((?:REQ|ISM|ANN)-\d{4}(?:\s*/\s*(?:REQ|ISM|ANN)-\d{4})*)\s*[–-]?\s*(.*)$", RegexOptions.Singleline);

    // Quita el emoji del inicio (🟢, 🟡...): el color lo pone la etiqueta.
    public static string Limpiar(string? texto) => texto is null ? "" : EmojiInicial.Replace(texto, "").Trim();

    // Alta = roja, Media = amarilla, Baja = verde.
    public static string Prioridad(string? valor)
    {
        var t = Limpiar(valor).TrimEnd('.').ToLowerInvariant();
        return t switch
        {
            "alta" => "pill roja",
            "media" => "pill amarilla",
            "baja" => "pill verde",
            _ => "pill gris"
        };
    }

    // Cumple / Fortalece = verde, Pendiente / Parcial = amarilla, No cumple = roja.
    // Si el texto no lo dice, manda el emoji del Excel (🟢 🟡 🔴).
    public static string Resultado(string? valor)
    {
        var t = Limpiar(valor).ToLowerInvariant();
        if (t.StartsWith("no cumple")) return "pill roja";
        if (t.Contains("pendiente") || t.Contains("parcial") || t.StartsWith("puede") || t.StartsWith("verificar")) return "pill amarilla";
        if (t.Contains("cumple") || t.Contains("fortalece") || t.Contains("evidencia") || t == "verdadero") return "pill verde";
        var v = valor ?? "";
        if (v.Contains("🔴")) return "pill roja";
        if (v.Contains("🟡") || v.Contains("🟠")) return "pill amarilla";
        if (v.Contains("🟢") || v.Contains("✅")) return "pill verde";
        return "pill gris";
    }

    // Texto de la etiqueta de resultado. Si en el Excel solo venía el emoji, se escribe qué significa.
    public static string TextoResultado(string? valor)
    {
        var t = Limpiar(valor);
        if (t.Length > 0) return t;
        return Resultado(valor) switch
        {
            "pill verde" => "Cumple",
            "pill amarilla" => "Parcial",
            "pill roja" => "No cumple",
            _ => ""
        };
    }

    // ¿El resultado cuenta como cumplido? (sirve para marcar "Realizado" solo)
    public static bool EsCumple(string? valor) => Resultado(valor) == "pill verde";

    public static string SiNo(string? valor) => valor == "Sí" ? "pill verde" : "pill roja";

    // "REQ-0042 / REQ-0043 Nombramientos" -> ("REQ-0042 / REQ-0043", "Nombramientos")
    public static (string Ids, string Resto) SepararIds(string? texto)
    {
        var m = IdsInicial.Match(texto ?? "");
        return m.Success ? (m.Groups[1].Value, m.Groups[2].Value) : ("", texto ?? "");
    }
}
