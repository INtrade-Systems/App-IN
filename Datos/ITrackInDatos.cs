namespace TrackIN.Datos;

// El "contrato" de los datos: lo que las pantallas pueden pedir.
// Hay dos versiones que lo cumplen:
//   DatosEjemplo -> datos en memoria (para probar pantallas sin SQL Server)
//   DatosSql     -> la base real CatalogoMaestroISO
// Las pantallas no saben cuál se usa: se elige en MainWindow.xaml.cs.
public interface ITrackInDatos
{
    // Las 4 hojas
    Task<List<DocMaestroFila>> HojaDocMaestroAsync();
    Task<List<RequerimientoFila>> HojaRequerimientosAsync();
    Task<List<EstatusFila>> HojaEstatusAsync();
    Task<List<DocAdicionalFila>> HojaDocAdicionalesAsync();
    Task<List<DocMaestroFila>> DocumentosCompletadosAsync();   // los que están al 100%
    Task<List<string>> NombresDocumentosMaestrosAsync();

    // Para el formulario
    Task<List<string>> CategoriasAsync();
    Task<List<CategoriaResumen>> CategoriasResumenAsync();
    Task<(int Codigo, decimal Orden)> SiguientesAsync();
    Task<List<string>> IdsRequerimientosAsync();          // todos los IDs (para proponer el siguiente y evitar repetidos)
    Task<DocumentoEdicion?> DocumentoAsync(int codigo);   // documento completo con sus requerimientos y evaluaciones

    // Escribir
    // Cada documento conserva su código: al eliminar uno, su código queda libre y nadie se mueve.
    // Solo si se pide "recorrer" al usar un código ocupado, los documentos seguidos desde ahí suben un lugar.
    Task<string?> NombreDocumentoAsync(int codigo);              // null si el código está libre
    Task GuardarDocumentoAsync(DocumentoEdicion documento, bool recorrer = false);                       // nuevo
    Task<int> ActualizarDocumentoAsync(DocumentoEdicion documento, int codigoOriginal, bool recorrer = false); // editar: regresa el código final
    Task EliminarDocumentoAsync(int codigo);
    Task MarcarRealizadoAsync(string idRequerimiento, bool realizado);

    // Bitácora: quién cambió qué y cuándo
    Task<List<BitacoraFila>> BitacoraAsync(int? codigoDocumento = null);      // cambios de un documento
    Task<List<BitacoraFila>> HistorialRequerimientoAsync(string idRequerimiento);
    Task<UltimosCambios> UltimosCambiosAsync();                               // el último de cada documento y requerimiento

    // Usuarios (correo + contraseña de TrackIN) y roles
    Task<bool> HayAdministradorAsync();                                  // false = primera vez: hay que crear el primero
    Task CrearPrimerAdministradorAsync(string correo, string contrasena);
    Task<SesionUsuario> IniciarSesionAsync(string correo, string contrasena);
    void CerrarSesion();
    Task<SesionUsuario?> RestaurarSesionAsync(string correo);   // vuelve a abrir la sesión guardada en el navegador (null si ya no sirve)
    Task CambiarMiContrasenaAsync(string actual, string nueva);
    Task<List<UsuarioRol>> UsuariosAsync();                              // solo Administrador
    Task EditarUsuarioAsync(string correo, string nuevoCorreo, string? nombre, Rol rol);   // nombre, correo y rol

    // Registro: entra como Consulta y queda sin confirmar hasta habilitarla desde el correo
    Task<string> RegistrarseAsync(string nombre, string correo, string contrasena);   // regresa el código del correo
    Task<(string Nombre, string Codigo)> NuevoCodigoAsync(string correo);
    Task<bool> ConfirmarCuentaAsync(string correo, string codigo);
    Task<bool> CuentaConfirmadaAsync(string correo);
    Task CambiarRolAsync(string correo, Rol rol);                        // Rol.SinAcceso le quita el acceso

    // ¿Olvidaste tu contraseña?: código por correo (30 minutos) y contraseña nueva
    Task<(string Nombre, string Codigo)?> SolicitarRestablecerAsync(string correo);   // null si el correo no tiene cuenta activa
    Task<bool> CodigoRestablecerValidoAsync(string correo, string codigo);
    Task RestablecerContrasenaAsync(string correo, string codigo, string nueva);

    // Liberación de documentos y su estado (En proceso / Editable / Público / Obsoleto)
    Task<List<PasoLiberacion>> LiberacionesAsync();
    Task MarcarPasoAsync(int codigo, string paso, string? comentario, string? motivo = null);   // motivo: obligatorio para suplentes

    // Funciones en la liberación (solo el Administrador las asigna)
    Task<List<ResponsablePaso>> ResponsablesAsync();
    Task<List<UsuarioCorto>> UsuariosActivosAsync();
    Task CambiarFuncionAsync(string usuario, string funcion);   // FuncionLiberacion.Lista o "Sin función"

    // Evidencias de la difusión (el archivo se copia a CarpetaEvidencias)
    Task<List<EvidenciaDifusion>> EvidenciasAsync();
    Task AgregarEvidenciaAsync(int codigo, string tipo, string archivoOrigen);
    Task QuitarEvidenciaAsync(int id);
    // Avisos por correo: interruptor (solo Administrador) y registro de lo enviado
    Task<bool> AvisosCorreoEncendidosAsync();
    Task CambiarAvisosCorreoAsync(bool encendido);
    Task<List<AvisoCorreo>> UltimosAvisosAsync(int cuantos = 30);
    Task<int?> ApartarAvisoAsync(int codigo, string usuario, string tipo, string paso, DateTime? vence);   // null = ya se había mandado
    Task AnularAvisoAsync(int id);

    Task DesmarcarPasoAsync(int codigo, string paso);
    Task CambiarEstadoAsync(int codigo, string estado);

    // Documentos adicionales
    Task GuardarDocAdicionalAsync(DocAdicionalEdicion adicional);   // nuevo (Id = 0) o editar
    Task EliminarDocAdicionalAsync(int idDocAdicional);
}
