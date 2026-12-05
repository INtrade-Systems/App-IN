namespace TrackIN.Datos;

// Una fila de cada hoja. Los nombres coinciden con los alias de las consultas en DatosSql.

public sealed class DocMaestroFila
{
    public decimal? Orden { get; set; }
    public int Codigo { get; set; }
    public string Documento { get; set; } = "";
    public string? Categoria { get; set; }
    public string? Tipo { get; set; }
    public string? Iso20000 { get; set; }
    public string? Iso27001 { get; set; }
    public string? Prioridad { get; set; }
    public int Requerimientos { get; set; }
    public int Completados { get; set; }
    public decimal Avance { get; set; }
    public string? Descripcion { get; set; }
    public string? Comentarios { get; set; }
    public string? Estado { get; set; }
    public string? ArchivoPdf { get; set; }   // archivo del documento (PDF, Word...)
    public string EstadoDocumento { get; set; } = "En proceso";   // En proceso / Editable / Público / Obsoleto

    public bool Completo => Requerimientos > 0 && Completados == Requerimientos;
}

public sealed class RequerimientoFila
{
    public int? Numero { get; set; }
    public string Id { get; set; } = "";
    public string? Clausula { get; set; }
    public string? Requisito { get; set; }
    public string? Realizado { get; set; }
    public string? EvidenciaEsperada { get; set; }
    public string? DocumentoProbable { get; set; }
    public int CodigoMaestro { get; set; }
    public string? Documento { get; set; }
    public string? TipoEvidencia { get; set; }
    public string? Responsable { get; set; }
    public string? Criticidad { get; set; }
    public string? Comentarios { get; set; }
    public string? Pendiente { get; set; }
    public string? Norma { get; set; }
    public int? PaginaNorma { get; set; }       // página de la cláusula dentro del PDF de la norma
    public string? ArchivoNorma { get; set; }   // PDF de la norma (tabla NORMA)
    public string? Seccion { get; set; }            // dónde se cumple (evaluación)
    public int? PaginaDocumento { get; set; }       // página del documento donde se cumple
    public string? ArchivoDocumento { get; set; }   // archivo del documento maestro
}

public sealed class CategoriaResumen
{
    public string Categoria { get; set; } = "";
    public int? Cantidad { get; set; }   // cuántos documentos maneja (tabla de la hoja Doc Maestro del Excel)
}

public sealed class EstatusFila
{
    public int Documento { get; set; }
    public string? NombreDocumento { get; set; }
    public string Id { get; set; } = "";
    public string? Clausula { get; set; }
    public string? Resultado { get; set; }
    public string? Seccion { get; set; }
    public string? Comentario { get; set; }
    public int? PaginaDocumento { get; set; }       // página donde está la evidencia
    public string? ArchivoDocumento { get; set; }   // PDF del documento maestro
    public string? Realizado { get; set; }
    public bool Evaluado { get; set; }              // false = todavía no tiene evaluación
}

public sealed class DocAdicionalFila
{
    public string? Documento { get; set; }
    public string? Requisito { get; set; }
    public string? Aporte { get; set; }
    public string? Resultado { get; set; }
    public int IdDocAdicional { get; set; }
    public string? Vinculados { get; set; }
}

// Lo que llena el formulario de documento adicional.
public sealed class DocAdicionalEdicion
{
    public int Id { get; set; }                    // 0 = nuevo
    public string Documento { get; set; } = "";
    public string? Requisito { get; set; }
    public string? Aporte { get; set; }
    public string? Resultado { get; set; }
    public List<string> Vinculados { get; set; } = new();
}

// ---------- Lo que llena el formulario de documento (nuevo o editar) ----------

public sealed class DocumentoEdicion
{
    public int Codigo { get; set; }
    public string Nombre { get; set; } = "";
    public string? Categoria { get; set; }
    public string? Tipo { get; set; } = "Procedimiento";
    public string? Prioridad { get; set; } = "Media";
    public decimal? Orden { get; set; }
    public string? Descripcion { get; set; }
    public string? Comentarios { get; set; }
    public string? ArchivoPdf { get; set; }
    public bool Activo { get; set; } = true;     // false = archivado por una persona
    public bool Iso20000 { get; set; }
    public bool Iso27001 { get; set; }
    public List<RequerimientoEdicion> Requerimientos { get; set; } = new();
}

public sealed class RequerimientoEdicion
{
    public string Id { get; set; } = "";
    public bool Existente { get; set; }          // ya está en la base (su ID no se puede cambiar)
    public string? Clausula { get; set; }
    public string? Requisito { get; set; }
    public string Norma { get; set; } = "ISO 20000";
    public bool Realizado { get; set; }
    public string? EvidenciaEsperada { get; set; }
    public string? TipoEvidencia { get; set; }
    public string? Responsable { get; set; }
    public string? Criticidad { get; set; }

    // Su evaluación (hoja "Estatus de Requerimientos")
    public string? Resultado { get; set; }
    public string? Seccion { get; set; }          // en qué parte del documento se cumple
    public int? PaginaDocumento { get; set; }
    public string? Comentario { get; set; }

    // Solo para la pantalla
    public bool IdAutomatico { get; set; }        // el ID lo propuso la app (se ajusta si cambia la norma)
    public bool Expandido { get; set; }

    public bool TieneEvaluacion =>
        !string.IsNullOrWhiteSpace(Resultado) || !string.IsNullOrWhiteSpace(Seccion)
        || PaginaDocumento is not null || !string.IsNullOrWhiteSpace(Comentario);

    public bool TieneDetalle =>
        TieneEvaluacion || !string.IsNullOrWhiteSpace(EvidenciaEsperada) || !string.IsNullOrWhiteSpace(TipoEvidencia)
        || !string.IsNullOrWhiteSpace(Responsable) || !string.IsNullOrWhiteSpace(Criticidad);

    public bool EstaVacio =>
        string.IsNullOrWhiteSpace(Clausula) && string.IsNullOrWhiteSpace(Requisito) && !TieneDetalle && !Realizado;
}

// Una línea de la bitácora de cambios (tabla BITACORA_CAMBIOS).
public sealed class BitacoraFila
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; }
    public string Usuario { get; set; } = "";
    public string Accion { get; set; } = "";
    public int? CodigoDocumento { get; set; }
    public string? Documento { get; set; }
    public string? IdRequerimiento { get; set; }
    public string? Campo { get; set; }
    public string? ValorAnterior { get; set; }
    public string? ValorNuevo { get; set; }
    public string? NombreUsuario { get; set; }   // nombre y apellido de la cuenta (si lo tiene)
    public string Nombre => string.IsNullOrWhiteSpace(NombreUsuario) ? Utilidades.Nombres.Corto(Usuario) : NombreUsuario;
}

// Quién hizo el último cambio y cuándo.
public sealed record UltimoCambio(string Usuario, DateTime Fecha, string? NombreCompleto = null)
{
    // Nombre y apellido si la cuenta lo tiene; si no, la parte del correo antes de la @ ("JOVA\dell" -> "dell").
    public string Nombre => string.IsNullOrWhiteSpace(NombreCompleto) ? Utilidades.Nombres.Corto(Usuario) : NombreCompleto;
}

public sealed record UltimosCambios(Dictionary<int, UltimoCambio> Documentos, Dictionary<string, UltimoCambio> Requerimientos)
{
    public static readonly UltimosCambios Vacio = new(new(), new(StringComparer.OrdinalIgnoreCase));
}

// ---------------- Roles ----------------
// Se guardan en la tabla USUARIO (relacionada con BITACORA_CAMBIOS). Cada quien entra con su correo.
public enum Rol { SinAcceso = 0, Publico = 1, Consulta = 2, Editor = 3, Administrador = 4 }

// Cómo se escribe cada rol en la base y en pantalla ("Público" lleva acento; el enum no puede).
public static class Roles
{
    public static string Texto(Rol r) => r == Rol.Publico ? "Público" : r.ToString();
    public static Rol Leer(string? s) => s == "Público" ? Rol.Publico : Enum.TryParse<Rol>(s, out var r) ? r : Rol.SinAcceso;
}

public sealed record UsuarioRol(string Usuario, Rol Rol, string? NombreCompleto = null, bool Confirmado = true, DateTime? Alta = null)
{
    public string Nombre => string.IsNullOrWhiteSpace(NombreCompleto) ? Utilidades.Nombres.Corto(Usuario) : NombreCompleto;
}

// Contraseña correcta, pero la persona todavía no habilita su cuenta desde el correo.
public sealed class CuentaSinConfirmar(string correo) : InvalidOperationException("Todavía no habilitas tu cuenta. Revisa tu correo.")
{
    public string Correo { get; } = correo;
}

public sealed record SesionUsuario(string Correo, Rol Rol, string? Nombre = null);

// ---------------- Liberación de documentos ----------------
public static class LiberacionDoc
{
    // En orden: no se puede marcar un paso sin el anterior.
    public static readonly string[] Pasos = { "Revisión de control documental", "Autorización", "Publicación", "Difusión" };
    public const string Publicacion = "Publicación";
    public static readonly string[] Estados = { "En proceso", "Editable", "Público", "Obsoleto" };

    // Qué es cada paso, en palabras de quien lo marca (se muestra en la pantalla Liberación).
    public static readonly IReadOnlyDictionary<string, string> QueEs = new Dictionary<string, string>
    {
        ["Revisión de control documental"] = "Control documental revisa que el documento tenga el formato, el código, el nombre y la versión correctos.",
        ["Autorización"] = "El responsable del documento aprueba su contenido y da el visto bueno para publicarlo.",
        ["Publicación"] = "El documento se pone a disposición de todos: pasa a Público y aparece en el buscador de Inicio.",
        ["Difusión"] = "Se avisa a las personas involucradas que el documento ya está vigente. Aquí termina la liberación.",
    };

    // Lo que confirma quien da clic en "Marcar" (se muestra en la ventana de confirmación).
    public static readonly IReadOnlyDictionary<string, string> Confirmas = new Dictionary<string, string>
    {
        ["Revisión de control documental"] = "Confirmas que ya revisaste el formato, el código, el nombre y la versión del documento, y que están correctos.",
        ["Autorización"] = "Confirmas que el responsable del documento revisó su contenido y aprobó que se publique.",
        ["Publicación"] = "Confirmas que el documento ya está disponible para todos. Desde ahora su estado será Público y lo podrá ver cualquier rol.",
        ["Difusión"] = "Confirmas que ya se avisó a las personas involucradas (por correo, junta o capacitación) que el documento está vigente.",
    };

    // Qué significa cada estado del documento.
    public static readonly IReadOnlyDictionary<string, string> QueEsEstado = new Dictionary<string, string>
    {
        ["En proceso"] = "Se está elaborando.",
        ["Editable"] = "Se está corrigiendo o actualizando.",
        ["Público"] = "Liberado: lo ven todos.",
        ["Obsoleto"] = "Ya no está vigente.",
    };
}

public sealed record PasoLiberacion(int Codigo, string Paso, string Usuario, DateTime Fecha, string? Comentario)
{
    public string Nombre => Utilidades.Nombres.Corto(Usuario);
}
