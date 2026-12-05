# TrackIN

Catálogo Maestro ISO 20000 · ISO 27001 de InTrade Systems.

Aplicación de escritorio para controlar los documentos del sistema de gestión, los requisitos de las normas que cubre cada uno, la evidencia de cumplimiento, la liberación de documentos y la bitácora de quién cambió qué.

## Qué hace

- **Inicio:** buscador de documentos, requerimientos y evidencias.
- **Doc Maestro, Requerimientos y Estatus:** avance de cada documento y evaluación de cada requisito, con la sección y página donde se cumple.
- **Doc adicionales:** formatos y registros que apoyan a los requisitos.
- **Liberación:** revisión, autorización, publicación y difusión de cada documento, con quién y cuándo.
- **Usuarios y roles:** Público, Consulta, Editor y Administrador. Cada persona entra con su correo de la empresa.
- **Bitácora:** cada cambio queda registrado con su autor, fecha y valor anterior y nuevo.

## Tecnología

- .NET 10 · WPF + Blazor Hybrid (WebView2)
- SQL Server (base `CatalogoMaestroISO`) · Dapper

## Cómo ejecutarlo

1. Restaurar la base de datos en SQL Server.
2. Pedir el archivo `appsettings.json` al responsable del proyecto y colocarlo junto a `TrackIN.csproj`.
3. Abrir `TrackIN.csproj` y ejecutar.

## Estructura

| Carpeta | Contenido |
|---|---|
| `Pages` | Pantallas de la aplicación |
| `Componentes` | Piezas reutilizables (buscador, inicio de sesión, filtros, historial) |
| `Layout` | Menú lateral y barra superior |
| `Datos` | Acceso a la base de datos y bitácora |
| `Servicios` | Sesión, correo y plantillas |
| `Utilidades` | Cifrado de contraseñas y búsqueda |
| `wwwroot` | Estilos, imágenes y scripts |
| `Docs` | Diagrama E-R de la base |

## Importante

La configuración (`appsettings.json`) no se sube al repositorio porque contiene datos internos y credenciales.

Uso interno de InTrade Systems.
