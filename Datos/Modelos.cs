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
    public string? Autor { get; set; }         // correo del autor (dueño) del documento
    public string? AutorNombre { get; set; }   // su nombre, si la cuenta lo tiene
    public string? Normas { get; set; }        // "ISO 20000,ISO 27001"
    public DateTime? FechaEntrega { get; set; } // fecha en que el autor debe entregar el documento (opcional)

    public bool Completo => Requerimientos > 0 && Completados == Requerimientos;
    public IEnumerable<string> ListaNormas => (Normas ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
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
    public string? Autor { get; set; }           // correo del autor (dueño): hace la difusión
    public DateTime? FechaEntrega { get; set; }  // opcional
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

// Cómo se escribe cada rol.
//   Valor: lo que se guarda en la base (USUARIO.Rol); no cambia aunque cambie el nombre en pantalla.
//   Texto: lo que ve la persona. Para renombrar el rol de solo lectura basta con cambiar NombreConsulta.
public static class Roles
{
    public const string NombreConsulta = "Lector";

    public static string Valor(Rol r) => r == Rol.Publico ? "Público" : r.ToString();
    public static string Texto(Rol r) => r == Rol.Consulta ? NombreConsulta : Valor(r);
    // "Público" y "Lector" son un solo rol: quien quedó como Público entra como Lector.
    public static Rol Leer(string? s) =>
        s == "Público" ? Rol.Consulta : s == NombreConsulta ? Rol.Consulta : Enum.TryParse<Rol>(s, out var r) ? r : Rol.SinAcceso;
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
    public const string Autorizacion = "Autorización";
    public const string Difusion = "Difusión";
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

public sealed record PasoLiberacion(int Codigo, string Paso, string Usuario, DateTime Fecha, string? Comentario, string? Motivo, string? NombreUsuario)
{
    public string Nombre => string.IsNullOrWhiteSpace(NombreUsuario) ? Utilidades.Nombres.Corto(Usuario) : NombreUsuario;
    public bool ComoSuplente => !string.IsNullOrWhiteSpace(Motivo);
}

// Quién puede marcar un paso de la liberación (tabla RESPONSABLE_PASO). Norma solo aplica a Autorización.
public sealed record ResponsablePaso(int Id, string Paso, string? Norma, string Usuario, string Tipo, string? NombreUsuario)
{
    public const string Titular = "Titular";
    public const string Suplente = "Suplente";
    public string Nombre => string.IsNullOrWhiteSpace(NombreUsuario) ? Utilidades.Nombres.Corto(Usuario) : NombreUsuario;
    public bool EsSuplente => Tipo == Suplente;
}

// Un archivo que prueba la difusión de un documento (tabla EVIDENCIA_DIFUSION).
// Función de una cuenta en la liberación. Se elige en "Usuarios y roles" y se guarda como filas de RESPONSABLE_PASO.
// El autor de cada documento (difusión) se elige en el propio documento.
public sealed record FuncionLiberacion(string Nombre, string QueHace, (string Paso, string? Norma, string Tipo)[] Pasos)
{
    public const string Ninguna = "Sin función", Mixta = "Personalizada";

    public static readonly FuncionLiberacion[] Lista =
    {
        new("Control documental", "Revisa (formato, código, nombre, versión) y publica los documentos.",
            new[] { (LiberacionDoc.Pasos[0], (string?)null, ResponsablePaso.Titular), (LiberacionDoc.Publicacion, (string?)null, ResponsablePaso.Titular) }),
        new("Autoriza ISO 27001", "Autoriza los documentos que cubren ISO 27001.",
            new[] { (LiberacionDoc.Autorizacion, (string?)"ISO 27001", ResponsablePaso.Titular) }),
        new("Autoriza ISO 20000", "Autoriza los documentos que cubren ISO 20000.",
            new[] { (LiberacionDoc.Autorizacion, (string?)"ISO 20000", ResponsablePaso.Titular) }),
        new("Director (suplente)", "Puede cubrir la publicación y la difusión, escribiendo el motivo.",
            new[] { (LiberacionDoc.Publicacion, (string?)null, ResponsablePaso.Suplente), (LiberacionDoc.Difusion, (string?)null, ResponsablePaso.Suplente) }),
    };

    // Nombre de la función que corresponde a las filas de una persona.
    public static string De(IEnumerable<ResponsablePaso> filas)
    {
        var mias = filas.Select(r => (r.Paso, r.Norma, r.Tipo)).ToHashSet();
        if (mias.Count == 0) return Ninguna;
        return Lista.FirstOrDefault(f => f.Pasos.ToHashSet().SetEquals(mias))?.Nombre ?? Mixta;
    }
}

// Un aviso por correo ya enviado (tabla AVISO_CORREO).
public sealed record AvisoCorreo(int Id, int Codigo, string Documento, string Usuario, string? NombreUsuario,
                                 string Tipo, string Paso, DateTime? Vence, DateTime Fecha)
{
    public const string TeToca = "Te toca", PorVencer = "Por vencer", Vencido = "Vencido";
    public string Nombre => string.IsNullOrWhiteSpace(NombreUsuario) ? Usuario : NombreUsuario!;
}

public sealed record EvidenciaDifusion(int Id, int Codigo, string Tipo, string Archivo, string NombreOriginal, string Usuario, DateTime Fecha, string? NombreUsuario)
{
    public static readonly string[] Tipos = { "Fotografía", "Lista de asistencia", "Presentación", "Otro" };
    public string Nombre => string.IsNullOrWhiteSpace(NombreUsuario) ? Utilidades.Nombres.Corto(Usuario) : NombreUsuario;
}

// Una cuenta activa para elegirla en una lista (autor, responsables).
public sealed record UsuarioCorto(string Usuario, string? Nombre)
{
    public string Texto => string.IsNullOrWhiteSpace(Nombre) ? Usuario : $"{Nombre} · {Usuario}";
}
