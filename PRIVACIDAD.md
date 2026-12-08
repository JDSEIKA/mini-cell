# Privacidad de Mini Excel

Mini Excel funciona **sin cuenta y sin telemetría**. No envía datos de tus libros ni estadísticas de uso.

## Qué se guarda en tu equipo

- **Libros y acciones**: los archivos que abres o guardas, en la carpeta que elijas, y el sidecar `<libro>.mxactions.xml` junto al libro.
- **Recuperación**: copias cifradas con DPAPI en `%APPDATA%\MiniExcel\Recovery`, solo del usuario actual. Se conservan las 10 más recientes y se borran las de más de 30 días.
- **Preferencias**: recientes, ajustes de actualización y zoom en `%APPDATA%\MiniExcel`.
- **Errores**: `%LOCALAPPDATA%\MiniExcel\Logs\error.log` con versión, sistema y la excepción. No se sube a ningún servidor.

## Comprobación de actualizaciones

Al arrancar (si está activada) Mini Excel consulta la API pública de GitHub para saber la última versión. La petición incluye la versión instalada, pero **no** datos del libro ni identificadores personales. La descarga de la nueva versión la haces tú desde el navegador.

## Cómo borrar tus datos

- Desinstala desde Aplicaciones instaladas: borra el programa y los accesos directos.
- Borra manualmente `%APPDATA%\MiniExcel` y `%LOCALAPPDATA%\MiniExcel` para eliminar preferencias, recuperación y logs.
- Los archivos `.xlsx` y sus `.mxactions.xml` se borran como cualquier archivo.