using Microsoft.AspNetCore.DataProtection;
using TrackIN.Componentes;
using TrackIN.Datos;
using TrackIN.Servicios;

// TrackIN web: el servidor de la empresa muestra las pantallas y habla con la base de datos.
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseStaticWebAssets();   // sirve los archivos de Blazor también con "dotnet run" (sin esto la página se queda en blanco)
builder.Host.UseWindowsService();   // si se instala como servicio de Windows, arranca solo con el servidor

builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// Las llaves que firman la sesión y los enlaces de archivos se guardan en disco, para que no se pierdan al reiniciar.
var llaves = Path.Combine(AppContext.BaseDirectory, "llaves");
Directory.CreateDirectory(llaves);
var proteccion = builder.Services.AddDataProtection().SetApplicationName("TrackIN").PersistKeysToFileSystem(new DirectoryInfo(llaves));
if (OperatingSystem.IsWindows()) proteccion.ProtectKeysWithDpapi();   // se cifran con Windows: solo la cuenta que ejecuta el sitio las lee

// Cada persona que entra tiene sus propios servicios (así nadie comparte sesión con otra).
builder.Services.AddScoped<ITrackInDatos, DatosSql>();
builder.Services.AddScoped<Sesion>();
builder.Services.AddScoped<Avisos>();             // mensajes de 3 segundos que se desvanecen
builder.Services.AddScoped<EstadoPantallas>();    // recuerda filtros y búsquedas al regresar
builder.Services.AddScoped<BuscadorArchivos>();
builder.Services.AddScoped<CorreosRecientes>();   // correos usados en este navegador   // abre los PDF desde el servidor
// Compartidos por todos.
builder.Services.AddSingleton<EntregaArchivos>();        // entrega los archivos del servidor al navegador
builder.Services.AddSingleton<ReceptorConfirmacion>();   // enlaces de los correos (habilitar cuenta, restablecer contraseña)
builder.Services.AddSingleton<AvisosCorreo>();           // avisos por correo de la liberación
builder.Services.AddHostedService<RevisorAvisos>();      // los revisa solo, aunque nadie tenga la app abierta

var app = builder.Build();

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/error");
app.MapGet("/error", () => Results.Content("Ocurrió un error. Regresa a TrackIN e inténtalo de nuevo.", "text/plain; charset=utf-8"));
app.UseStaticFiles();
app.UseAntiforgery();

// Botón del correo "Habilitar mi cuenta" / "Elegir contraseña nueva".
app.MapGet("/confirmar", async (string? c, string? k, ReceptorConfirmacion r) => Results.Content(await r.ConfirmarAsync(c ?? "", k ?? ""), "text/html; charset=utf-8"));
app.MapGet("/restablecer", async (string? c, string? k, ReceptorConfirmacion r) => Results.Content(await r.RestablecerAsync(c ?? "", k ?? ""), "text/html; charset=utf-8"));
// Archivos (PDF, evidencias): solo con el enlace temporal que genera la app a quien ya inició sesión.
app.MapGet("/archivo/{token}", (string token, EntregaArchivos entrega) => entrega.Servir(token));

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
