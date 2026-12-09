# Servidor MCP de Mini Cell

Mini Cell puede exponer su instancia abierta a un cliente MCP (IA) mediante un
servidor local **opt-in**. No se abre ningún puerto si no se inicia con
`--control`.

## 1. Abrir Mini Cell en modo control

```powershell
MiniCell.exe --control
```

Escribe `%APPDATA%\MiniCell\control.json` con puerto, token aleatorio y PID.
El servidor escucha solo en `127.0.0.1` y desaparece al cerrar la aplicación.

## 2. Configurar el cliente MCP

Servidor por stdio:

```json
{
  "mcpServers": {
    "mini-cell": {
      "command": "C:\\Users\\TU_USUARIO\\AppData\\Local\\Programs\\MiniCell\\MiniCell.exe",
      "args": ["--mcp"]
    }
  }
}
```

El proceso `--mcp` no abre ventana: lee el archivo de control y reenvía las
llamadas a la instancia abierta.

## 3. Herramientas

| Herramienta | Qué hace |
|---|---|
| `minicell_state` | Archivo, hojas, hoja activa, selección y cambios sin guardar |
| `minicell_list_sheets` | Nombres de las hojas |
| `minicell_get_range` | Lee un rango (`Hoja1!A1:C10` o `A1:C10`) |
| `minicell_set_cell` | Escribe un valor |
| `minicell_set_formula` | Escribe una fórmula |
| `minicell_recalculate` | Recalcula el libro |
| `minicell_new` | Crea un libro nuevo; pide guardar si hay cambios |
| `minicell_get_format` | Consulta el formato de una celda |
| `minicell_save` | Guarda; la interfaz pide confirmación al usuario |
| `minicell_open` | Abre un libro local con extensión soportada; exige que no haya cambios sin guardar |
| `minicell_export_pdf` | Exporta una hoja a un PDF nuevo; no sobrescribe |

## Seguridad

- Solo `127.0.0.1`, nunca red externa.
- Token aleatorio de 32 bytes por ejecución; se borra al cerrar.
- Guardar y cada `set_cell`/`set_formula` requieren confirmación en la interfaz; las escrituras se pueden deshacer.
- Abrir pide confirmación, solo admite archivos locales con extensión soportada y rechaza rutas UNC.
- Exportar PDF exige `.pdf`, rechaza rutas UNC y no sobrescribe un archivo existente.
- Máximo 4 MB, 30 segundos, 16 conexiones simultáneas, 50.000 celdas y 2 MB de texto por lectura.
- No hay herramienta para cerrar, borrar archivos ni ejecutar comandos.
- El modo control es opt-in. Si el usuario lo activa, queda activo en los siguientes inicios hasta que lo desactive desde **Archivo → Control MCP…**.

## Limitaciones actuales

- Debe haber una instancia abierta con `--control` o con el control activado por el usuario.
- Una sola instancia por usuario.
- La edición se hace sobre el libro abierto. `minicell_open` solo abre archivos locales compatibles y no admite rutas UNC.
- Guardar en un libro cifrado usa el mismo diálogo de confirmación; la contraseña no se expone al cliente MCP.