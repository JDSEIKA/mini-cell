# Instalador de Mini Cell

Genera:

```text
dist/MiniCell-Setup-<versión>.exe
```

## Características

- Instalación **para todos los usuarios** en `Program Files` (requiere administrador).
- También permite elegir instalación solo para el usuario actual desde el asistente.
- Página de licencia (MIT) y aviso de privacidad.
- Acceso directo en el menú Inicio y, opcionalmente, en el escritorio.
- Desinstalador en Aplicaciones instaladas.
- Incluye `LICENSE`, `README.md`, `CHANGELOG.md` y `MiniCell.exe.config` (DPI).
- Firma opcional con `MCEX_SIGN_CERT`.
- Cada release publica `SHA256SUMS.txt`.
- Si existe una instalación antigua en `%LOCALAPPDATA%\Programs\MiniExcel`, el instalador **no copia** su ejecutable ni su configuración sobre la versión nueva: renombra la carpeta a `MiniExcel.pre-migracion` para conservarla como copia recuperable. Si no puede renombrarla, no borra nada.

## Compilar

Requiere Inno Setup 6:

```powershell
winget install JRSoftware.InnoSetup
.\installer\build-inno.ps1 -Version 1.0.1
```

## Publicar

```powershell
.\release.ps1 -Version 1.0.1 -Stable -Notes "Qué cambia"
```

Compila, prueba, genera el instalador, crea el zip y los hashes, hace commit, etiqueta y publica el release.

## Nota sobre Defender

Algunos antivirus marcan los instaladores recién compilados como sospechosos (falso positivo por heurística). Firmar el ejecutable con un certificado reduce estos avisos.