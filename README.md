# TrackIN

Catálogo Maestro ISO 20000 · ISO 27001 de InTrade Systems.

Sitio web interno para controlar los documentos del sistema de gestión, los requisitos de las normas que cubre cada uno, la evidencia de cumplimiento, la liberación de documentos y la bitácora de quién cambió qué.

## Qué hace

- **Inicio:** buscador de documentos, requerimientos y evidencias.
- **Doc Maestro, Requerimientos y Estatus:** avance de cada documento y evaluación de cada requisito, con la sección y página donde se cumple.
- **Doc adicionales:** formatos y registros que apoyan a los requisitos.
- **Liberación:** revisión, autorización, publicación y difusión de cada documento, con quién y cuándo.
- **Usuarios y roles:** Lector, Editor y Administrador. Cada persona se registra y entra con su correo de la empresa.
- **Bitácora:** cada cambio queda registrado con su autor, fecha y valor anterior y nuevo.

## Tecnología

- .NET 10 · Blazor (sitio web en el servidor)
- SQL Server (base `CatalogoMaestroISO`) · Dapper

## Cómo ejecutarlo

1. Restaurar la base de datos en SQL Server.
2. Pedir el archivo `appsettings.json` al responsable del proyecto y colocarlo junto a `TrackIN.csproj` (hay una plantilla en `appsettings.ejemplo.json`).
3. Ejecutar con `dotnet run` y abrir la dirección que indique (por defecto `http://localhost:5000`).
4. En el servidor: `dotnet publish -c Release`, copiar la carpeta publicada y su `appsettings.json`, y ejecutar `TrackIN.exe` (o instalarlo como servicio de Windows).

## Estructura

| Carpeta | Contenido |
|---|---|
| `Pages` | Pantallas de la aplicación |
| `Componentes` | Piezas reutilizables (buscador, inicio de sesión, filtros, historial) |
| `Layout` | Menú lateral y barra superior |
| `Datos` | Acceso a la base de datos y bitácora |
| `Servicios` | Sesión, correo, archivos y avisos |
| `Utilidades` | Cifrado de contraseñas y búsqueda |
| `wwwroot` | Estilos, imágenes y scripts |
| `Docs` | Diagrama E-R de la base |

## Importante

La configuración (`appsettings.json`) no se sube al repositorio porque contiene datos internos y credenciales.

Uso interno de InTrade Systems.
