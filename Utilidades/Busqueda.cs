using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Components;

namespace TrackIN.Utilidades;

// Búsqueda sin importar mayúsculas ni acentos: "politica" encuentra "Política".
public static class TextoBusqueda
{
    // Misma longitud que el original (letra por letra), para poder resaltar en el texto original.
    public static string Normalizar(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (c < 128 || char.IsSurrogate(c)) { sb.Append(char.ToLowerInvariant(c)); continue; }   // ASCII y emojis (🟢) tal cual
            var d = c.ToString().Normalize(NormalizationForm.FormD);
            sb.Append(char.ToLowerInvariant(d.Length > 0 && CharUnicodeInfo.GetUnicodeCategory(d[0]) != UnicodeCategory.NonSpacingMark ? d[0] : c));
        }
        return sb.ToString();
    }

    public static string[] Palabras(string? consulta) =>
        Normalizar(consulta).Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct().ToArray();

    // Texto con las palabras buscadas marcadas en <mark>. Si es largo, solo el pedazo alrededor de la primera coincidencia.
    public static MarkupString Resaltar(string? texto, string[] palabras, int maximo = 0)
    {
        if (string.IsNullOrEmpty(texto)) return new MarkupString("");
        var norm = Normalizar(texto);
        int inicio = 0, fin = texto.Length;
        if (maximo > 0 && texto.Length > maximo)
        {
            var primera = palabras.Select(p => norm.IndexOf(p, StringComparison.Ordinal)).Where(i => i >= 0).DefaultIfEmpty(0).Min();
            inicio = Math.Max(0, Math.Min(primera - maximo / 3, texto.Length - maximo));
            fin = Math.Min(texto.Length, inicio + maximo);
        }
        var marcas = new bool[texto.Length];
        foreach (var p in palabras.Where(p => p.Length > 0))
            for (var i = norm.IndexOf(p, StringComparison.Ordinal); i >= 0; i = norm.IndexOf(p, i + p.Length, StringComparison.Ordinal))
                for (var k = i; k < i + p.Length; k++) marcas[k] = true;

        var sb = new StringBuilder();
        if (inicio > 0) sb.Append("…");
        // Se codifica por tramos (no letra por letra) para no partir emojis.
        for (var i = inicio; i < fin;)
        {
            var j = i;
            while (j < fin && marcas[j] == marcas[i]) j++;
            var tramo = WebUtility.HtmlEncode(texto[i..j]);
            sb.Append(marcas[i] ? $"<mark>{tramo}</mark>" : tramo);
            i = j;
        }
        if (fin < texto.Length) sb.Append("…");
        return new MarkupString(sb.ToString());
    }
}
