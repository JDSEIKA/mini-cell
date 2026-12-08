# MSIX x64 de revisión

Este paquete contiene `MiniCell.exe` x64 y los assets del manifiesto.

## Archivos

```text
MiniCell-0.0.171.0-x64.msix           paquete firmado con certificado de desarrollo
MiniCell-0.0.171.0-x64-unsigned.msix  mismo paquete sin firmar, para inspección
MiniCellDev.cer                       certificado público usado para firmar
```

## Inspeccionar sin instalar

```powershell
makeappx unpack /p .\MiniCell-0.0.171.0-x64.msix /d .\revision
```

Dentro están:

```text
AppxManifest.xml
MiniCell.exe
Assets\Square44x44Logo.png
Assets\Square150x150Logo.png
Assets\Wide310x150Logo.png
Assets\StoreLogo.png
```

## Instalar en un equipo de prueba

El paquete está firmado con un certificado autofirmado. Windows no lo instala hasta confiar en el certificado.

En una sesión **elevada**:

```powershell
Import-Certificate -FilePath .\MiniCellDev.cer `
  -CertStoreLocation Cert:\LocalMachine\TrustedPeople

Add-AppxPackage -Path .\MiniCell-0.0.171.0-x64.msix
```

Desinstalar:

```powershell
Get-AppxPackage -Name JDSEIKA.MiniCell | Remove-AppxPackage
```

No confíes en `MiniCellDev.cer` fuera de un equipo de prueba. Para distribución pública hace falta un certificado de firma de código de confianza o publicar en Microsoft Store.

## Limitaciones

- Es **x64**. En Windows ARM64 se ejecuta bajo emulación, no de forma nativa.
- No incluye autoactualización MSIX todavía.
- El actualizador de la app comprueba GitHub y avisa; no reemplaza el paquete.
- Para MSIX ARM64 nativo hace falta el port a .NET 8/10 ARM64.
