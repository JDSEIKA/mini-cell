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
| `minicell_save` | Guarda; la interfaz pide confirmación al usuario |
| `minicell_open` | Abre otro libro; exige que no haya cambios sin guardar |
| `minicell_export_pdf` | Exporta una hoja a PDF |

## Seguridad

- Solo `127.0.0.1`, nunca red externa.
- Token aleatorio de 32 bytes por ejecución; se borra al cerrar.
- Guardar requiere confirmación en la interfaz.
- No hay herramienta para cerrar, borrar archivos ni ejecutar comandos.
- El modo control es opcional; sin `--control` no existe servidor.

## Limitaciones actuales

- Debe haber una instancia abierta con `--control`.
- Una sola instancia por usuario.
- La edición se hace sobre el libro abierto; para abrir otro archivo, hazlo
  desde la interfaz.
- Guardar en un libro cifrado usa el mismo diálogo de confirmación; la contraseña no se expone al cliente MCP.