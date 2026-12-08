# Instalador básico para GitHub Releases

Genera:

```text
dist/MiniExcel-Setup-0.0.173.exe
```

Características:

- instalación **por usuario**, sin administrador;
- destino: `%LOCALAPPDATA%\Programs\MiniExcel`;
- acceso directo en el menú Inicio;
- acceso directo opcional en el escritorio;
- desinstalador en Aplicaciones instaladas;
- opción de iniciar al terminar.

No modifica asociaciones de archivos, no escribe en `Program Files` y no requiere .NET adicional: usa .NET Framework 4.8, incluido en Windows 10/11.

## Requisito

Inno Setup 6:

```powershell
winget install JRSoftware.InnoSetup
```

## Publicar una versión (incluye instalador)

```powershell
.\release.ps1 -Version 0.0.174 -Notes "Cambios de la versión"
```

El script compila, ejecuta las pruebas, genera el instalador, deja en `dist` solo la versión actual, crea el zip mínimo, hace commit, etiqueta, sube a `main` y publica el release con **instalador + zip + ejecutable**.

Sin publicar (solo comprobar):

```powershell
.\release.ps1 -Version 0.0.174 -DryRun
```
## Compilar

Requiere Inno Setup 6:

```powershell
.\installer\build-installer.ps1
```

Si `ISCC.exe` no está en la ruta habitual:

```powershell
$env:INNO_SETUP_ISCC = 'C:\ruta\a\ISCC.exe'
.\installer\build-installer.ps1
```

## Firma

El instalador se genera **sin firmar**. Windows SmartScreen puede mostrar una advertencia. Para distribuirlo masivamente conviene firmarlo con un certificado de firma de código de confianza:

```powershell
signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 `
  /f cert.pfx /p PASSWORD .\dist\MiniExcel-Setup-0.0.173.exe
```

## Notas

- El instalador es x64.
- En Windows ARM64 se ejecuta bajo emulación x64.
- El paquete MSIX es un canal distinto; no se mezcla con este instalador.
- No incluye actualización automática. La app comprueba GitHub y avisa, pero no reemplaza el instalador.
