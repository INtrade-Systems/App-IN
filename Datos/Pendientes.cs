namespace TrackIN.Datos;

// "Mis pendientes": qué le toca a una persona en la liberación y qué plazos están vencidos o por vencer.
// Lo usan Inicio (el cuadro) y Liberación (quién puede marcar cada paso).
public sealed record Pendiente(DocMaestroFila Doc, string Que, string Detalle, DateTime? Vence, string Nivel)
{
    public const string Vencido = "vencido", PorVencer = "por-vencer", Normal = "";
}

public static class Pendientes
{
    public const int AvisoDifusion = 2;   // días antes del plazo de difusión en que se pone naranja
    public const int AvisoEntrega = 3;    // días antes de la fecha de entrega en que se pone naranja

    public static bool Es(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    // Responsables asignados a este paso para este documento (en Autorización, solo los de sus normas).
    public static IEnumerable<ResponsablePaso> DelPaso(IEnumerable<ResponsablePaso> responsables, DocMaestroFila d, string paso) =>
        responsables.Where(r => r.Paso == paso && (r.Norma is null || d.ListaNormas.Contains(r.Norma)));

    // Papel de la persona en el paso: "Titular", "Suplente" o null si no le toca (el autor cuenta como titular de la difusión).
    public static string? Papel(IEnumerable<ResponsablePaso> responsables, DocMaestroFila d, string paso, string? usuario)
    {
        if (paso == LiberacionDoc.Difusion && Es(d.Autor, usuario)) return ResponsablePaso.Titular;
        var mios = DelPaso(responsables, d, paso).Where(r => Es(r.Usuario, usuario)).ToList();
        return mios.Any(r => !r.EsSuplente) ? ResponsablePaso.Titular : mios.Count > 0 ? ResponsablePaso.Suplente : null;
    }

    public static List<Pendiente> De(string? usuario, List<DocMaestroFila> docs, List<PasoLiberacion> pasos,
                                     List<ResponsablePaso> responsables, DateTime hoy)
    {
        var lista = new List<Pendiente>();
        if (string.IsNullOrWhiteSpace(usuario)) return lista;
        hoy = hoy.Date;
        var porDoc = pasos.ToLookup(p => p.Codigo);

        foreach (var d in docs.Where(x => x.EstadoDocumento != "Obsoleto"))
        {
            var marcados = porDoc[d.Codigo].ToDictionary(p => p.Paso);
            var siguiente = LiberacionDoc.Pasos.FirstOrDefault(p => !marcados.ContainsKey(p));

            // 1) El paso que sigue me toca (solo si ya cumple todos sus requerimientos).
            if (d.Completo && siguiente is not null && Papel(responsables, d, siguiente, usuario) is { } papel)
            {
                DateTime? vence = null;
                var nivel = Pendiente.Normal;
                var detalle = papel == ResponsablePaso.Suplente ? "Te toca marcarlo como suplente" : "Te toca marcarlo";
                if (siguiente == LiberacionDoc.Difusion && marcados.TryGetValue(LiberacionDoc.Publicacion, out var pub))
                {
                    vence = pub.Fecha.Date.AddDays(Configuracion.PlazoDifusion(d.Tipo));
                    nivel = Nivel(vence.Value, hoy, AvisoDifusion);
                    detalle += $" · publicado el {pub.Fecha:dd/MM/yyyy}";
                }
                lista.Add(new Pendiente(d, siguiente, detalle, vence, nivel));
            }

            // 2) Soy el autor y tiene fecha de entrega: cuenta hasta que pasa a revisión de control documental.
            if (Es(d.Autor, usuario) && d.FechaEntrega is { } entrega && !marcados.ContainsKey(LiberacionDoc.Pasos[0]))
                lista.Add(new Pendiente(d, "Entrega del documento",
                    d.Completo ? "Falta la revisión de control documental" : $"Lleva {d.Completados} de {d.Requerimientos} requerimientos",
                    entrega.Date, Nivel(entrega.Date, hoy, AvisoEntrega)));
        }

        // Primero lo vencido, luego lo que vence antes, luego lo que no tiene fecha.
        return lista.OrderBy(p => p.Nivel == Pendiente.Vencido ? 0 : p.Nivel == Pendiente.PorVencer ? 1 : 2)
                    .ThenBy(p => p.Vence ?? DateTime.MaxValue).ThenBy(p => p.Doc.Codigo).ToList();
    }

    private static string Nivel(DateTime vence, DateTime hoy, int aviso) =>
        vence < hoy ? Pendiente.Vencido : (vence - hoy).TotalDays <= aviso ? Pendiente.PorVencer : Pendiente.Normal;

    // "Venció hace 3 días" / "Vence hoy" / "Vence mañana" / "Vence en 5 días (12/12/2026)"
    public static string TextoVence(DateTime vence, DateTime hoy)
    {
        var dias = (int)(vence.Date - hoy.Date).TotalDays;
        return dias switch
        {
            < -1 => $"Venció hace {-dias} días ({vence:dd/MM/yyyy})",
            -1 => $"Venció ayer ({vence:dd/MM/yyyy})",
            0 => "Vence hoy",
            1 => "Vence mañana",
            _ => $"Vence en {dias} días ({vence:dd/MM/yyyy})",
        };
    }
}
