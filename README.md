# Mini Cell

Hoja de cálculo nativa para Windows, en un solo ejecutable y sin dependencias externas.

**Versión actual: 1.2.114**

## Funciones principales

- Abre y guarda `.xlsx`, `.xlsm` (conservando macros), `.xls` (lectura), `.ods`, `.csv` y el formato nativo `.crb`.
- 457 funciones de hoja de cálculo con ayuda integrada.
- Fórmulas, referencias, rangos con nombre, tablas, filtros, validación y formato condicional.
- Gráficos, imágenes, impresión y exportación a PDF/A-3b.
- Grabador de acciones con deshacer agrupado y guía en la Ayuda.
- **Guardado con contraseña** en `.xlsx` (compatible con Excel) y `.crb` (AES-256 Agile).
- **Servidor MCP local opt-in** para controlar la aplicación desde un cliente de IA.

## Instalación

Descarga `MiniCell-Setup-1.2.114.exe` desde
[Releases](https://github.com/JDSEIKA/mini-cell/releases/latest).

- Instalación para todos los usuarios en `Program Files` (requiere administrador).
- También permite instalar solo para el usuario actual.
- Incluye licencia, README y configuración de DPI.

También hay un ZIP portable con `MiniCell.exe` y la documentación.

## Inicio rápido

1. Abre Mini Cell.
2. Escribe en las celdas o abre un archivo con **Ctrl+O**.
3. Guarda con **Ctrl+S**.
4. Para contraseña: **Archivo → Guardar con contraseña…**
5. Para control por IA: **Archivo → Control MCP…**

## Contraseña

- Cifrado ECMA-376 Agile, AES-256-CBC y SHA-512.
- Excel y LibreOffice piden la contraseña al abrir.
- **No hay recuperación** si se olvida.
- `.xlsx` y `.crb`. Los `.ods` protegidos **no están soportados** y se rechazan con un aviso; `.csv` tampoco admite contraseña.

## Servidor MCP

```powershell
MiniCell.exe --control
```

El cliente MCP ejecuta `MiniCell.exe --mcp`. Configuración y herramientas en
[MCP.md](MCP.md).

El servidor escucha solo en `127.0.0.1`, usa un token por sesión y pide
confirmación antes de guardar.

## Seguridad

Mini Cell trata cada archivo como no confiable: límites de tamaño, ZIP,
XML, imágenes, fórmulas y OLE2. Detalles y límites exactos en
[SEGURIDAD.md](SEGURIDAD.md).

Los binarios **no están firmados** con Authenticode. Para archivos no
confiables, usa una máquina virtual o un usuario aislado.

## Compilar y probar

Requisitos: Windows, .NET Framework 4.8 y, para el instalador, Inno Setup 6.

```powershell
.\build.ps1
```

Genera `dist\MiniCell.exe` y ejecuta la batería completa.

```powershell
.\installer\build-inno.ps1 -Version 1.2.114
```

```powershell
.\release.ps1 -Version 1.2.114 -Stable -Notes "Notas"
```

El release compila, prueba, genera instalador, ZIP y `SHA256SUMS.txt`, y publica.

## Documentación

- [CHANGELOG.md](CHANGELOG.md): historial de versiones.
- [PENDIENTES.md](PENDIENTES.md): trabajo pendiente y próximos pasos.
- [SEGURIDAD.md](SEGURIDAD.md): modelo de amenazas y límites.
- [MCP.md](MCP.md): servidor MCP.
- [PRIVACIDAD.md](PRIVACIDAD.md): datos locales y actualizaciones.
- [SIGNING.md](SIGNING.md): firma de código y hashes.
- [INSTALADOR-README.md](INSTALADOR-README.md): instalador.
- [FUNCIONES-AUDITORIA.md](FUNCIONES-AUDITORIA.md): auditoría de funciones frente a LibreOffice.

## Estructura

```text
src/          código C# (WinForms, motor, formatos, cifrado, MCP)
tests/        pruebas y corpus
installer/    instalador Inno Setup
packaging/    MSIX opcional
dist/         solo la versión actual
```

## Licencia

MIT. Ver [LICENSE](LICENSE).
