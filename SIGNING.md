# Firma y verificación

## Estado

Los binarios se publican **sin firmar** hasta que exista un certificado de firma de código. Windows SmartScreen mostrará "Editor desconocido" en ese caso.

## Firma con certificado

`release.ps1` firma automáticamente si defines:

```powershell
$env:MCEX_SIGN_CERT = 'C:\ruta\certificado.pfx'
$env:MCEX_SIGN_PASSWORD = 'contraseña'
```

Requiere `signtool.exe` en el PATH (Windows SDK). Si `MCEX_SIGN_CERT` no está definido, el release continúa y avisa.

Certificados válidos para distribución pública:

- **OV** (validación de organización): reduce avisos, pero SmartScreen puede tardar en ganar reputación.
- **EV** (validación extendida): reputación inmediata; requiere token físico o HSM.

## Hashes

Cada release publica `SHA256SUMS.txt` con el hash del ejecutable, el instalador y el zip:

```powershell
Get-FileHash .\MiniExcel-Setup-1.0.0.exe -Algorithm SHA256
```

Compara el resultado con el archivo publicado antes de ejecutar el instalador.

## Checklist de release

1. Compilar y pasar pruebas (`release.ps1` lo hace).
2. Firmar ejecutable e instalador (si hay certificado).
3. Generar `SHA256SUMS.txt` (automático).
4. Publicar release con instalador, zip, ejecutable y hashes.
5. Verificar la descarga en un equipo limpio.