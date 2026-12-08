using System.Globalization;

namespace TrackIN.Datos;

// DATOS DE EJEMPLO: fragmentos reales del Excel guardados en memoria.
// No usa SQL Server. Lo que agregues se pierde al cerrar la app (es solo para probar pantallas).
public sealed class DatosEjemplo : ITrackInDatos
{
    private sealed record Doc(int Codigo, string Nombre, string? Categoria, string? Tipo, string? Prioridad,
                              decimal? Orden, string? Descripcion, bool Iso20000, bool Iso27001);
    private sealed record Req(string Id, string? Clausula, string? Requisito, bool Realizado, string? Evidencia,
                              string? DocProbable, int CodigoMaestro, string Norma, string? TipoEvidencia,
                              string? Responsable, string? Criticidad);
    private sealed record Est(string Id, string? Resultado, string? Seccion, string? Comentario);

    private readonly List<string> categorias = new()
    {
        "Gobierno del SGS",
        "Gestión del SGS",
        "Gestión de Servicios",
        "Operación del Servicio",
        "Seguridad de la Información",
        "Evaluación y Cumplimiento"
    };

    private readonly List<Doc> docs = new()
    {
        new(16, "Portafolio y Catálogo de Servicios", null, "Manual", "Alta", 1.1m, "Describe los servicios ofrecidos, sus características, responsables, alcance, niveles de soporte y condiciones de prestación.", true, false),
        new(17, "Gestión de Niveles de Servicio (SLA, OLA y UC)", null, "Procedimiento", "Alta", 1.2m, "Regula el establecimiento, seguimiento y revisión de los acuerdos de nivel de servicio con clientes y proveedores internos y externos.", true, false),
        new(5, "Roles, Responsabilidades y Autoridades", null, "Manual", "Alta", 3m, "Define la estructura organizacional del SGS, los roles involucrados, sus responsabilidades, autoridades y niveles de decisión.", true, true),
        new(1, "Manual del Sistema de Gestión de Servicios (SGS)", null, "Manual", "Alta", 6m, "Describe la estructura general del Sistema de Gestión, su alcance, interacción de procesos, políticas, responsabilidades y la forma en que la organización cumple los requisitos de las normas ISO aplicables.", true, true),
        new(9, "Gestión de Riesgos y Oportunidades", null, "Procedimiento", "Alta", 8m, "Define la metodología para identificar, analizar, evaluar, tratar y monitorear riesgos y oportunidades relacionados con los servicios y la seguridad de la información.", true, true),
        new(38, "Gestión del Cumplimiento Legal, Regulatorio y Contractual", null, "Procedimiento", "Alta", 10m, "Establece el proceso para identificar, evaluar, documentar, mantener actualizados y verificar el cumplimiento de los requisitos legales, regulatorios, contractuales y normativos aplicables a la organización, asegurando su incorporación al SGS y al SGSI, así como el seguimiento de los cambios que puedan afectar la prestación de los servicios y la seguridad de la información.", true, true)
    };

    private readonly List<Req> reqs = new()
    {
        new("REQ-0008", "4.3.c", "Definir los servicios incluidos en el SGS", false, "Lista de servicios", "Catálogo de Servicios", 16, "ISO 20000", "Documento", "Dirección TI", "Alta"),
        new("REQ-0070", "6.3.a", "Incluir lista de servicios", false, "Catálogo", "Catálogo de Servicios", 16, "ISO 20000", "Documento", "TI", "Alta"),
        new("REQ-0124", "8.2.1", "Clasificar los servicios.", false, "Catálogo", "Catálogo de Servicios", 16, "ISO 20000", "Documento", "Servicios TI", "Media"),
        new("REQ-0129", "8.2.2", "Definir el Catálogo de Servicios.", false, "Documento vigente", "Catálogo de Servicios", 16, "ISO 20000", "Documento", "Dirección TI", "Alta"),
        new("REQ-0130", "8.2.2", "Mantener actualizado el Catálogo de Servicios.", false, "Control de versiones", "Catálogo de Servicios", 16, "ISO 20000", "Registro", "Dirección TI", "Alta"),
        new("REQ-0131", "8.2.2", "Publicar el Catálogo para los usuarios autorizados.", false, "Portal, Intranet", "Catálogo de Servicios", 16, "ISO 20000", "Evidencia operativa", "TI", "Media"),
        new("REQ-0132", "8.2.2", "Definir la información mínima de cada servicio.", false, "Fichas del servicio", "Catálogo de Servicios", 16, "ISO 20000", "Documento", "Servicios TI", "Alta"),
        new("REQ-0133", "8.2.2", "Identificar propietario de cada servicio.", false, "Matriz RACI", "Catálogo de Servicios", 16, "ISO 20000", "Documento", "Dirección TI", "Alta"),
        new("8.3-013", "8.3.3", "Acordar formalmente los servicios con el cliente.", false, "SLA firmado.", "Acuerdo de Nivel de Servicio.", 17, "ISO 20000", "Documento.", "Dirección TI", "Alta"),
        new("8.3-039", "8.3.4.2", "Formalizar acuerdos internos.", false, "OLA firmado.", "Acuerdo Operacional.", 17, "ISO 20000", "Documento.", "Dirección TI", "Alta"),
        new("8.3-015", "8.3.3", "Los SLA deben basarse en requisitos documentados.", false, "Matriz de requisitos.", "Catálogo de Servicios.", 17, "ISO 20000", "Documento.", "Responsable Servicio", "Alta"),
        new("8.3-044", "8.3.4.2", "Monitorear desempeño.", false, "Indicadores.", "Dashboard.", 17, "ISO 20000", "Registro.", "Responsable Servicio", "Alta"),
        new("REQ-0136", "8.2.2", "Identificar acuerdos relacionados con el servicio.", false, "SLA, OLA, UC", "Gestión de Niveles de Servicio", 17, "ISO 20000", "Documento", "Servicios TI", "Alta"),
        new("8.3-040", "8.3.4.2", "Definir objetivos del servicio.", false, "OLA.", "OLA.", 17, "ISO 20000", "Documento.", "Responsable Servicio", "Alta"),
        new("ANN-0004", "A.5.2 Roles y responsabilidades", "Definir los roles y responsabilidades de seguridad de la información.", true, "Organigrama y matriz de responsabilidades.", "Manual de Organización de Seguridad", 5, "ISO 27001", "Documento", null, null),
        new("ANN-0005", "A.5.2 Roles y responsabilidades", "Asignar formalmente las responsabilidades de seguridad al personal correspondiente.", true, "Nombramientos o cartas de asignación.", "Manual de Organización de Seguridad", 5, "ISO 27001", "Registro", null, null),
        new("REQ-0041", "5.3", "Comunicar responsabilidades", true, "Evidencias", "Organigrama", 5, "ISO 20000", "Registro", "RRHH", "Media"),
        new("REQ-0022", "5.1.c", "Asignar niveles de autoridad", true, "Organigrama", "Organigrama SGS", 5, "ISO 20000", "Documento", "Dirección", "Alta"),
        new("ISM-0037", "5.3", "Comunicar las responsabilidades asignadas.", true, "Evidencias de comunicación.", "Organigrama.", 5, "ISO 27001", "Registro", "RRHH", "Media"),
        new("ANN-0009", "A.5.4 Responsabilidades de la dirección", "Los responsables deberán asegurar el cumplimiento de las políticas en sus áreas.", true, "Seguimiento de cumplimiento y revisiones.", "Procedimiento de Liderazgo del SGSI", 5, "ISO 27001", "Registro", null, null),
        new("ANN-0096", "A.6.4 Proceso disciplinario", "Establecer un proceso disciplinario para atender incumplimientos de seguridad de la información.", true, "Procedimiento documentado.", "Procedimiento Disciplinario de Seguridad", 5, "ISO 27001", "Documento", null, null),
        new("ANN-0097", "A.6.4 Proceso disciplinario", "Aplicar y documentar las acciones disciplinarias conforme al procedimiento establecido.", false, "Expedientes disciplinarios.", "Procedimiento Disciplinario de Seguridad", 5, "ISO 27001", "Registro", null, null),
        new("ISM-0038", "5.3", "Asignar un responsable del cumplimiento del SGSI.", true, "Nombramiento oficial.", "Roles del SGSI.", 5, "ISO 27001", "Documento", "Dirección General", "Alta"),
        new("ISM-0039", "5.3", "Asignar un responsable del reporte del desempeño del SGSI.", true, "Nombramiento oficial.", "Roles del SGSI.", 5, "ISO 27001", "Documento", "Dirección General", "Alta"),
        new("REQ-0042", "5.3.a", "Nombrar responsable del cumplimiento del SGS", true, "Nombramiento", "Roles SGS", 5, "ISO 20000", "Documento", "Dirección", "Alta"),
        new("REQ-0043", "5.3.b", "Nombrar responsable del reporte del desempeño", true, "Nombramiento", "Roles SGS", 5, "ISO 20000", "Documento", "Dirección", "Alta"),
        new("REQ-0066", "6.2.2.c", "Definir responsables", true, "Matriz RACI", "Roles SGS", 5, "ISO 20000", "Documento", "Dirección", "Alta"),
        new("REQ-0073", "6.3.d", "Definir autoridades y responsabilidades", true, "Organigrama", "Roles SGS", 5, "ISO 20000", "Documento", "Dirección", "Alta"),
        new("REQ-0040", "5.3", "Definir responsabilidades del SGS", true, "Matriz RACI", "Roles y Responsabilidades", 5, "ISO 20000", "Documento", "Dirección", "Alta"),
        new("ISM-0027", "5.1", "Apoyar otros roles de gestión para demostrar liderazgo.", true, "Nombramientos.", "Roles y Responsabilidades.", 5, "ISO 27001", "Documento", "Dirección", "Media"),
        new("ISM-0036", "5.3", "Asignar responsabilidades y autoridades del SGSI.", true, "Matriz RACI.", "Roles y Responsabilidades.", 5, "ISO 27001", "Documento", "Dirección", "Alta"),
        new("ISM-0073", "7.4", "Definir quién será responsable de realizar las comunicaciones.", true, "Matriz RACI.", "Roles y Responsabilidades.", 5, "ISO 27001", "Documento", "Dirección", "Media"),
        new("ISM-0106", "9.1", "Definir quién realizará el seguimiento y medición.", true, "Matriz RACI.", "Roles y Responsabilidades.", 5, "ISO 27001", "Documento", "Dirección", "Media"),
        new("REQ-0010", "4.3", "Mantener documentado el alcance del SGS", true, "Documento vigente", "Alcance del SGS", 1, "ISO 20000", "Documento", "Líder de Control Documental", "Alta"),
        new("REQ-0006", "4.3.a", "Definir el alcance considerando el contexto", false, "Documento de alcance", "Alcance del SGS", 1, "ISO 20000", "Documento", "Dirección", "Alta"),
        new("REQ-0007", "4.3.b", "Considerar requisitos de partes interesadas para definir el alcance", false, "Justificación del alcance", "Alcance del SGS", 1, "ISO 20000", "Documento", "Dirección", "Alta"),
        new("REQ-0009", "4.3", "Identificar la organización responsable del SGS", false, "Alcance firmado", "Alcance del SGS", 1, "ISO 20000", "Documento", "Dirección General", "Alta"),
        new("REQ-0076", "6.3.g", "Definir tecnologías que soportan el SGS", false, "Inventario", "Arquitectura TI", 1, "ISO 20000", "Documento", "TI", "Media"),
        new("REQ-0011", "4.4", "Establecer el SGS", false, "Evidencia de implementación", "Manual del SGS", 1, "ISO 20000", "Documento", "Dirección", "Alta"),
        new("ISM-0015", "4.4", "Establecer el SGSI.", false, "Evidencia de implementación.", "Manual del SGSI.", 1, "ISO 27001", "Documento", "Dirección", "Alta"),
        new("ISM-0016", "4.4", "Implementar el SGSI.", false, "Procesos implementados.", "Manual del SGSI.", 1, "ISO 27001", "Registro", "Toda la organización", "Alta"),
        new("ISM-0047", "6.1", "Determinar los controles necesarios para el tratamiento de riesgos.", false, "Declaración de Aplicabilidad.", "Declaración de Aplicabilidad (SoA).", 9, "ISO 27001", "Documento", "Seguridad TI", "Alta"),
        new("ISM-0048", "6.1", "Comparar los controles seleccionados con el Anexo A.", false, "Declaración de Aplicabilidad.", "Declaración de Aplicabilidad (SoA).", 9, "ISO 27001", "Documento", "Seguridad TI", "Alta"),
        new("ISM-0049", "6.1", "Justificar la inclusión o exclusión de controles.", false, "Declaración de Aplicabilidad.", "Declaración de Aplicabilidad (SoA).", 9, "ISO 27001", "Documento", "Seguridad TI", "Alta"),
        new("ISM-0044", "6.1", "Realizar la evaluación de riesgos.", false, "Informe de evaluación.", "Evaluación de Riesgos.", 9, "ISO 27001", "Registro", "Líder del SGSI", "Alta"),
        new("ISM-0096", "8.2", "Realizar evaluaciones de riesgos de seguridad de la información a intervalos planificados.", false, "Informe de evaluación.", "Evaluación de Riesgos.", 9, "ISO 27001", "Registro", "Líder SGSI", "Alta"),
        new("ISM-0097", "8.2", "Realizar evaluaciones cuando ocurran cambios significativos.", false, "Evaluación extraordinaria.", "Evaluación de Riesgos.", 9, "ISO 27001", "Registro", "Líder SGSI", "Alta"),
        new("ISM-0099", "8.2", "Conservar información documentada de los resultados de la evaluación de riesgos.", false, "Informe aprobado.", "Evaluación de Riesgos.", 9, "ISO 27001", "Registro", "Líder SGSI", "Alta"),
        new("REQ-0044", "6.1.1", "Identificar riesgos del SGS", false, "Matriz de Riesgos", "Gestión de Riesgos", 9, "ISO 20000", "Documento", "Dirección TI", "Alta")
    };

    private readonly List<Est> estatus = new()
    {
        new("ANN-0004", "🟢 Cumple", "3. Estructura organizacional; 5. Roles y responsabilidades; 8. Matriz RACI", "Define formalmente roles, responsabilidades y participación en SGS/SGSI."),
        new("ANN-0005", "🟢 Cumple", "10. Nombramiento y aceptación de responsabilidades", "Se establece el nombramiento formal, contenido mínimo, aceptación y conservación de evidencia."),
        new("REQ-0041", "🟢 Cumple", "9. Comunicación de responsabilidades", "Se establecen mecanismos de comunicación mediante reuniones, nombramientos, comunicaciones institucionales, documentos, RACI y capacitación."),
        new("REQ-0022", "🟢 Cumple", "6. Autoridades y niveles de decisión", "Se establecen niveles de autoridad, incluyendo Dirección General como máxima autoridad."),
        new("ISM-0037", "🟢 Cumple", "9. Comunicación de responsabilidades", "El documento define cómo comunicar responsabilidades y autoridades y qué debe comprender cada persona."),
        new("ANN-0009", "🟢 Cumple", "5. Roles; 6. Autoridades; 8. RACI", "Las responsabilidades de dirección y responsables de sistemas están definidas, incluyendo seguimiento y reporte. La ejecución se evidencia mediante registros del SGS/SGSI."),
        new("ANN-0096", "🟢 Cumple", "7. Procedimiento disciplinario de seguridad", "El documento ahora contiene un procedimiento formal para identificar, evaluar, investigar, clasificar y determinar medidas ante incumplimientos."),
        new("ANN-0097", "🟡 Pendiente de evidencia de aplicación", "7.10 Evidencia y registros; 7.11 Acciones posteriores; 7.12 Cierre", "El procedimiento está establecido, pero solo será demostrable mediante expedientes/registros cuando exista un caso disciplinario. No es necesario crear un expediente ficticio."),
        new("ISM-0038", "🟢 Cumple", "3. Estructura; 5.4 Responsable del SGSI; 10. Nombramientos", "El Director de TI está formalmente establecido como Responsable del SGSI."),
        new("ISM-0039", "🟢 Cumple", "5.4 Responsable del SGSI; 8.3 RACI", "El responsable del SGSI tiene responsabilidad sobre seguimiento, desempeño y reporte. La RACI asigna específicamente el reporte del desempeño del SGSI."),
        new("REQ-0042", "🟢 Cumple", "3. Estructura; 5.3 Responsable del SGS; 10. Nombramiento", "El Responsable del SGS está definido formalmente como Director de Administración y Finanzas."),
        new("REQ-0043", "🟢 Cumple", "8.3 Matriz RACI; 5.3 Responsable del SGS", "La RACI asigna el reporte del desempeño del SGS al Responsable del SGS."),
        new("REQ-0066", "🟢 Cumple", "8. Matriz RACI", "La matriz define quién ejecuta, quién tiene responsabilidad final, quién es consultado y quién es informado."),
        new("REQ-0073", "🟢 Cumple", "6. Autoridades y niveles de decisión", "Define autoridades para Dirección General, SGS, SGSI, cambios tecnológicos, riesgos, proveedores, documentos y escalamiento."),
        new("REQ-0040", "🟢 Cumple", "5. Roles y responsabilidades; 8. Matriz RACI", "Las responsabilidades del SGS están definidas y complementadas por la RACI."),
        new("ISM-0027", "🟢 Cumple", "3. Estructura; 5. Roles; 8. RACI", "El documento establece la participación coordinada de Dirección, responsables de sistemas, líderes de proceso y colaboradores."),
        new("ISM-0036", "🟢 Cumple", "5. Roles; 6. Autoridades; 8. RACI", "Responsabilidades y autoridades del SGSI están formalmente establecidas."),
        new("ISM-0073", "🟢 Cumple", "8. Matriz RACI; 9. Comunicación", "La RACI asigna responsabilidades para la comunicación del SGS/SGSI y el documento establece los mecanismos de comunicación."),
        new("ISM-0106", "🟢 Cumple", "8. Matriz RACI", "La matriz contempla explícitamente “Seguimiento, medición e indicadores”, asignando responsabilidad y autoridad.")
    };

    private readonly List<DocAdicionalFila> adicionales = new()
    {
        new() { IdDocAdicional = 1, Documento = "Formato Nombramiento", Requisito = "ANN-0005 – A.5.2 Asignar formalmente responsabilidades", Aporte = "🟢 Cumple mejor. El formato documenta nombramiento, responsabilidades y firmas.", Resultado = null, Vinculados = "ANN-0005" },
        new() { IdDocAdicional = 2, Documento = "Formato Nombramiento", Requisito = "ISM-0038 Responsable del cumplimiento del SGSI", Aporte = "🟢 Evidencia directa, siempre que exista el nombramiento firmado.", Resultado = null, Vinculados = "ISM-0038" },
        new() { IdDocAdicional = 3, Documento = "Formato Nombramiento", Requisito = "ISM-0039 Responsable del reporte de desempeño", Aporte = "🟢 Puede evidenciarse mediante nombramiento específico.", Resultado = null, Vinculados = "ISM-0039" },
        new() { IdDocAdicional = 4, Documento = "Formato Nombramiento", Requisito = "REQ-0042 / REQ-0043 Nombramientos formales", Aporte = "🟢 Cumple con el formato como evidencia.", Resultado = null, Vinculados = "REQ-0042, REQ-0043" },
        new() { IdDocAdicional = 5, Documento = "plantilla de documento", Requisito = "REQ-0040 / ISM-0036 Responsabilidades y autoridades", Aporte = "🟢 Fortalece el cumplimiento, complementando Roles y Responsabilidades.", Resultado = null, Vinculados = "ISM-0036, REQ-0040" },
        new() { IdDocAdicional = 6, Documento = "plantilla de documento", Requisito = "REQ-0099 / ISM-0077 Identificación de documentos", Aporte = "🟢 La plantilla/histórico aporta evidencia de control documental.", Resultado = null, Vinculados = "ISM-0077, REQ-0099" },
        new() { IdDocAdicional = 7, Documento = "plantilla de documento", Requisito = "REQ-0101 / ISM-0079 Revisión y aprobación", Aporte = "🟢 El formato contempla revisión y aprobación.", Resultado = null, Vinculados = "ISM-0079, REQ-0101" },
        new() { IdDocAdicional = 8, Documento = "Formato de Historico de versiones", Requisito = "REQ-0109 / ISM-0087 – Control de cambios: 🟢 registra versión, fecha y descripción de cambios.", Aporte = null, Resultado = null, Vinculados = "ISM-0087, REQ-0109" }
    };

    // ---------------- Las 4 hojas (misma lógica que las vistas de SQL) ----------------

    public Task<List<DocMaestroFila>> HojaDocMaestroAsync() => Task.FromResult(Documentos(completos: false));

    public Task<List<DocMaestroFila>> DocumentosCompletadosAsync() => Task.FromResult(Documentos(completos: true));

    public Task<List<string>> NombresDocumentosMaestrosAsync() => Task.FromResult(docs.Select(d => d.Nombre).ToList());

    private List<DocMaestroFila> Documentos(bool completos)
    {
        var filas = docs.Select(d =>
            {
                var r = reqs.Where(x => x.CodigoMaestro == d.Codigo).ToList();
                var hechos = r.Count(x => x.Realizado);
                return new DocMaestroFila
                {
                    Orden = d.Orden, Codigo = d.Codigo, Documento = d.Nombre, Categoria = d.Categoria, Tipo = d.Tipo,
                    Iso20000 = d.Iso20000 ? "✔" : "", Iso27001 = d.Iso27001 ? "✔" : "", Prioridad = d.Prioridad,
                    Requerimientos = r.Count, Completados = hechos,
                    Avance = r.Count == 0 ? 0 : Math.Round(100m * hechos / r.Count, 1),
                    Descripcion = d.Descripcion, Estado = "Activo"
                };
            })
            .Where(f => f.Completo == completos)
            .OrderBy(f => f.Orden).ThenBy(f => f.Codigo)
            .ToList();
        return filas;
    }

    public Task<List<RequerimientoFila>> HojaRequerimientosAsync()
    {
        var visibles = docs.ToDictionary(d => d.Codigo);
        var filas = reqs.Where(r => visibles.ContainsKey(r.CodigoMaestro))
            .OrderBy(r => r.CodigoMaestro).ThenBy(r => r.Id)
            .Select(r => new RequerimientoFila
            {
                Id = r.Id, Clausula = r.Clausula, Requisito = r.Requisito, Realizado = r.Realizado ? "Sí" : "No",
                EvidenciaEsperada = r.Evidencia, DocumentoProbable = r.DocProbable, CodigoMaestro = r.CodigoMaestro,
                Documento = visibles[r.CodigoMaestro].Nombre, TipoEvidencia = r.TipoEvidencia,
                Responsable = r.Responsable, Criticidad = r.Criticidad, Norma = r.Norma
            }).ToList();
        return Task.FromResult(filas);
    }

    public Task<List<EstatusFila>> HojaEstatusAsync()
    {
        var visibles = docs.ToDictionary(d => d.Codigo);
        var filas = reqs
            .Where(r => visibles.ContainsKey(r.CodigoMaestro))
            .OrderBy(r => r.CodigoMaestro).ThenBy(r => r.Id)
            .Select(r =>
            {
                var e = estatus.FirstOrDefault(x => x.Id == r.Id);
                return new EstatusFila
                {
                    Documento = r.CodigoMaestro, Id = r.Id, Clausula = r.Clausula,
                    NombreDocumento = visibles[r.CodigoMaestro].Nombre, Evaluado = e is not null,
                    Resultado = e?.Resultado, Seccion = e?.Seccion, Comentario = e?.Comentario,
                    Realizado = r.Realizado ? "Sí" : "No"
                };
            }).ToList();
        return Task.FromResult(filas);
    }

    public Task<List<DocAdicionalFila>> HojaDocAdicionalesAsync() => Task.FromResult(adicionales.ToList());

    public Task<List<string>> CategoriasAsync() => Task.FromResult(categorias.ToList());

    public Task<List<CategoriaResumen>> CategoriasResumenAsync() =>
        Task.FromResult(categorias.Select(c => new CategoriaResumen { Categoria = c }).ToList());

    public Task<(int Codigo, decimal Orden)> SiguientesAsync()
    {
        var codigo = docs.Count == 0 ? 1 : docs.Max(d => d.Codigo) + 1;
        var orden = Math.Floor(docs.Max(d => d.Orden) ?? 0) + 1;
        return Task.FromResult((codigo, orden));
    }

    public Task<List<string>> IdsRequerimientosAsync() => Task.FromResult(reqs.Select(r => r.Id).ToList());

    public Task<DocumentoEdicion?> DocumentoAsync(int codigo)
    {
        var d = docs.FirstOrDefault(x => x.Codigo == codigo);
        if (d is null) return Task.FromResult<DocumentoEdicion?>(null);
        return Task.FromResult<DocumentoEdicion?>(new DocumentoEdicion
        {
            Codigo = d.Codigo, Nombre = d.Nombre, Categoria = d.Categoria, Tipo = d.Tipo, Prioridad = d.Prioridad,
            Orden = d.Orden, Descripcion = d.Descripcion, Iso20000 = d.Iso20000, Iso27001 = d.Iso27001,
            Requerimientos = reqs.Where(r => r.CodigoMaestro == codigo).Select(r =>
            {
                var e = estatus.FirstOrDefault(x => x.Id == r.Id);
                return new RequerimientoEdicion
                {
                    Id = r.Id, Existente = true, Clausula = r.Clausula, Requisito = r.Requisito, Norma = r.Norma,
                    Realizado = r.Realizado, EvidenciaEsperada = r.Evidencia, TipoEvidencia = r.TipoEvidencia,
                    Responsable = r.Responsable, Criticidad = r.Criticidad,
                    Resultado = e?.Resultado, Seccion = e?.Seccion, Comentario = e?.Comentario
                };
            }).ToList()
        });
    }

    // Guardar: aplica las mismas reglas que la base (no repetir código ni IDs).
    // Los datos de ejemplo no llevan bitácora.
    public Task<List<BitacoraFila>> BitacoraAsync(int? codigoDocumento = null) => Task.FromResult(new List<BitacoraFila>());
    public Task<List<BitacoraFila>> HistorialRequerimientoAsync(string idRequerimiento) => Task.FromResult(new List<BitacoraFila>());
    public Task<UltimosCambios> UltimosCambiosAsync() => Task.FromResult(UltimosCambios.Vacio);
    public Task<bool> HayAdministradorAsync() => Task.FromResult(true);
    public Task EditarUsuarioAsync(string correo, string nuevoCorreo, string? nombre, Rol rol) => Task.CompletedTask;
    public Task<string> RegistrarseAsync(string nombre, string correo, string contrasena) => Task.FromResult("ABCD2345");
    public Task<(string Nombre, string Codigo)> NuevoCodigoAsync(string correo) => Task.FromResult((correo, "ABCD2345"));
    public Task<bool> ConfirmarCuentaAsync(string correo, string codigo) => Task.FromResult(true);
    public Task<bool> CuentaConfirmadaAsync(string correo) => Task.FromResult(true);
    public Task<List<PasoLiberacion>> LiberacionesAsync() => Task.FromResult(new List<PasoLiberacion>());
    public Task MarcarPasoAsync(int codigo, string paso, string? comentario, string? motivo = null) => Task.CompletedTask;
    public Task<List<ResponsablePaso>> ResponsablesAsync() => Task.FromResult(new List<ResponsablePaso>());
    public Task<List<UsuarioCorto>> UsuariosActivosAsync() => Task.FromResult(new List<UsuarioCorto>());
    public Task CambiarFuncionAsync(string usuario, string funcion) => Task.CompletedTask;
    public Task<List<EvidenciaDifusion>> EvidenciasAsync() => Task.FromResult(new List<EvidenciaDifusion>());
    public Task AgregarEvidenciaAsync(int codigo, string tipo, string archivoOrigen) => Task.CompletedTask;
    public Task QuitarEvidenciaAsync(int id) => Task.CompletedTask;
    public Task<bool> AvisosCorreoEncendidosAsync() => Task.FromResult(false);
    public Task CambiarAvisosCorreoAsync(bool encendido) => Task.CompletedTask;
    public Task<List<AvisoCorreo>> UltimosAvisosAsync(int cuantos = 30) => Task.FromResult(new List<AvisoCorreo>());
    public Task<int?> ApartarAvisoAsync(int codigo, string usuario, string tipo, string paso, DateTime? vence) => Task.FromResult<int?>(null);
    public Task AnularAvisoAsync(int id) => Task.CompletedTask;
    public Task DesmarcarPasoAsync(int codigo, string paso) => Task.CompletedTask;
    public Task CambiarEstadoAsync(int codigo, string estado) => Task.CompletedTask;
    public Task CrearPrimerAdministradorAsync(string correo, string contrasena) => Task.CompletedTask;
    public Task<SesionUsuario> IniciarSesionAsync(string correo, string contrasena) => Task.FromResult(new SesionUsuario(correo, Rol.Administrador));
    public void CerrarSesion() { }
    public Task<SesionUsuario?> RestaurarSesionAsync(string correo) => Task.FromResult<SesionUsuario?>(null);
    public Task CambiarMiContrasenaAsync(string actual, string nueva) => Task.CompletedTask;
    public Task<List<UsuarioRol>> UsuariosAsync() => Task.FromResult(new List<UsuarioRol>());
    public Task CambiarRolAsync(string correo, Rol rol) => Task.CompletedTask;
    public Task<(string Nombre, string Codigo)?> SolicitarRestablecerAsync(string correo) => Task.FromResult<(string, string)?>((correo, "ABCD2345"));
    public Task<bool> CodigoRestablecerValidoAsync(string correo, string codigo) => Task.FromResult(true);
    public Task RestablecerContrasenaAsync(string correo, string codigo, string nueva) => Task.CompletedTask;

    public Task<string?> NombreDocumentoAsync(int codigo) =>
        Task.FromResult(docs.FirstOrDefault(x => x.Codigo == codigo)?.Nombre);

    private void CambiarCodigo(int de, int a)
    {
        var i = docs.FindIndex(x => x.Codigo == de);
        if (i >= 0) docs[i] = docs[i] with { Codigo = a };
        for (var k = 0; k < reqs.Count; k++)
            if (reqs[k].CodigoMaestro == de) reqs[k] = reqs[k] with { CodigoMaestro = a };
    }

    // Hace lugar en "desde": recorre un lugar los documentos seguidos a partir de ahí, hasta el primer hueco.
    private void HacerLugar(int desde)
    {
        var bloque = new List<int>();
        foreach (var c in docs.Select(x => x.Codigo).Where(c => c >= desde).OrderBy(c => c))
        {
            if (c != desde + bloque.Count) break;
            bloque.Add(c);
        }
        for (var k = bloque.Count - 1; k >= 0; k--) CambiarCodigo(bloque[k], bloque[k] + 1);
    }

    public Task GuardarDocumentoAsync(DocumentoEdicion d, bool recorrer = false)
    {
        if (recorrer) HacerLugar(d.Codigo);
        if (docs.Any(x => x.Codigo == d.Codigo))
            throw new InvalidOperationException($"Ya existe un documento con el código {d.Codigo}.");
        var nuevos = d.Requerimientos.Where(r => !string.IsNullOrWhiteSpace(r.Id)).ToList();
        var repetido = nuevos.FirstOrDefault(r => reqs.Any(x => x.Id.Equals(r.Id.Trim(), StringComparison.OrdinalIgnoreCase)));
        if (repetido is not null)
            throw new InvalidOperationException($"El requerimiento {repetido.Id} ya existe.");

        docs.Add(ADoc(d));
        GuardarRequerimientos(d);
        return Task.CompletedTask;
    }

    public Task<int> ActualizarDocumentoAsync(DocumentoEdicion d, int codigoOriginal, bool recorrer = false)
    {
        if (d.Codigo != codigoOriginal)
        {
            CambiarCodigo(codigoOriginal, -1);
            if (recorrer) HacerLugar(d.Codigo);
            CambiarCodigo(-1, d.Codigo);
        }
        var i = docs.FindIndex(x => x.Codigo == d.Codigo);
        if (i < 0) throw new InvalidOperationException($"El documento {d.Codigo} ya no existe.");
        docs[i] = ADoc(d);
        var siguen = d.Requerimientos.Where(r => r.Existente).Select(r => r.Id).ToHashSet();
        foreach (var quitado in reqs.Where(r => r.CodigoMaestro == d.Codigo && !siguen.Contains(r.Id)).Select(r => r.Id).ToList())
        {
            reqs.RemoveAll(r => r.Id == quitado);
            estatus.RemoveAll(e => e.Id == quitado);
        }
        GuardarRequerimientos(d);
        return Task.FromResult(d.Codigo);
    }

    public Task EliminarDocumentoAsync(int codigo)
    {
        var ids = reqs.Where(r => r.CodigoMaestro == codigo).Select(r => r.Id).ToHashSet();
        estatus.RemoveAll(e => ids.Contains(e.Id));
        reqs.RemoveAll(r => r.CodigoMaestro == codigo);
        docs.RemoveAll(d => d.Codigo == codigo);
        return Task.CompletedTask;
    }

    public Task MarcarRealizadoAsync(string idRequerimiento, bool realizado)
    {
        var i = reqs.FindIndex(r => r.Id == idRequerimiento);
        if (i >= 0) reqs[i] = reqs[i] with { Realizado = realizado };
        return Task.CompletedTask;
    }

    private static Doc ADoc(DocumentoEdicion d) =>
        new(d.Codigo, d.Nombre.Trim(), string.IsNullOrWhiteSpace(d.Categoria) ? null : d.Categoria,
            d.Tipo, d.Prioridad, d.Orden, d.Descripcion, d.Iso20000, d.Iso27001);

    private void GuardarRequerimientos(DocumentoEdicion d)
    {
        foreach (var r in d.Requerimientos.Where(x => !string.IsNullOrWhiteSpace(x.Id)))
        {
            var id = r.Id.Trim();
            reqs.RemoveAll(x => x.Id == id);
            estatus.RemoveAll(x => x.Id == id);
            reqs.Add(new Req(id, r.Clausula, r.Requisito, r.Realizado, r.EvidenciaEsperada, null, d.Codigo, r.Norma,
                             r.TipoEvidencia, r.Responsable, r.Criticidad));
            if (r.TieneEvaluacion)
                estatus.Add(new Est(id, r.Resultado, r.Seccion, r.Comentario));
        }
    }

    // Documentos que se muestran en las hojas (los que no están al 100%).
    private Dictionary<int, Doc> Visibles() =>
        docs.Where(d =>
            {
                var r = reqs.Where(x => x.CodigoMaestro == d.Codigo).ToList();
                return !(r.Count > 0 && r.All(x => x.Realizado));
            })
            .ToDictionary(d => d.Codigo);

    public Task GuardarDocAdicionalAsync(DocAdicionalEdicion a)
    {
        if (docs.Any(d => d.Nombre.Equals(a.Documento.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"\"{a.Documento.Trim()}\" es un documento maestro; regístralo en \"Nuevo documento\".");
        adicionales.RemoveAll(x => x.IdDocAdicional == a.Id);
        var id = a.Id != 0 ? a.Id : (adicionales.Count == 0 ? 1 : adicionales.Max(x => x.IdDocAdicional) + 1);
        adicionales.Add(new DocAdicionalFila
        {
            IdDocAdicional = id, Documento = a.Documento.Trim(), Requisito = a.Requisito, Aporte = a.Aporte, Resultado = a.Resultado,
            Vinculados = a.Vinculados.Count == 0 ? null : string.Join(", ", a.Vinculados)
        });
        return Task.CompletedTask;
    }

    public Task EliminarDocAdicionalAsync(int id)
    {
        adicionales.RemoveAll(x => x.IdDocAdicional == id);
        return Task.CompletedTask;
    }
}
