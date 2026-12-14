param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$Notes = '',
    [switch]$DryRun,
    [switch]$Stable
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location $root

if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version invalida: $Version" }

# 1. Version en AssemblyInfo
$assembly = Join-Path $root 'src\AssemblyInfo.cs'
$text = Get-Content $assembly -Raw
$text = [regex]::Replace($text, 'AssemblyVersion\("\d+\.\d+\.\d+\.\d+"\)', "AssemblyVersion(`"$Version.0`")")
$text = [regex]::Replace($text, 'AssemblyFileVersion\("\d+\.\d+\.\d+\.\d+"\)', "AssemblyFileVersion(`"$Version.0`")")
Set-Content -Path $assembly -Value $text -Encoding UTF8

# 2. Compilar y probar
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'build.ps1')
if ($LASTEXITCODE -ne 0) { throw 'La compilacion o las pruebas fallaron' }
$exe = Join-Path $root 'dist\MiniCell.exe'
if (-not (Test-Path $exe)) { throw 'No se genero dist\MiniCell.exe' }

# 2b. Firma el ejecutable antes de empaquetarlo y de compilar el instalador.
function Sign-IfConfigured([string]$file) {
    if (-not $env:MCEX_SIGN_CERT) { Write-Host "Sin certificado: $file no se firma (MCEX_SIGN_CERT)."; return }
    $signtool = (Get-Command signtool.exe -ErrorAction SilentlyContinue)
    if (-not $signtool) { throw 'MCEX_SIGN_CERT definido pero signtool.exe no esta en PATH.' }
    $thumbprint = $null
    $imported = $false
    try {
        if ($env:MCEX_SIGN_PASSWORD) {
            # Nunca pasar la contraseña por la línea de comandos: se importa
            # temporalmente el PFX en el almacén del usuario y se firma por huella.
            $secure = ConvertTo-SecureString $env:MCEX_SIGN_PASSWORD -AsPlainText -Force
            $cert = Import-PfxCertificate -FilePath $env:MCEX_SIGN_CERT `
                -CertStoreLocation Cert:\CurrentUser\My -Password $secure -ErrorAction Stop
            if ($null -eq $cert -or [string]::IsNullOrWhiteSpace($cert.Thumbprint)) {
                throw 'No se pudo importar el certificado PFX para firmar.'
            }
            $thumbprint = $cert.Thumbprint
            $imported = $true
            $certArgs = @('sign','/fd','SHA256','/tr','http://timestamp.digicert.com','/td','SHA256','/sha1',$thumbprint)
        }
        else {
            $certArgs = @('sign','/fd','SHA256','/tr','http://timestamp.digicert.com','/td','SHA256','/f',$env:MCEX_SIGN_CERT)
        }
        $certArgs += $file
        & $signtool.Source @certArgs
        if ($LASTEXITCODE -ne 0) { throw "signtool fallo para $file" }
    }
    finally {
        if ($imported -and $thumbprint) {
            Remove-Item ("Cert:\CurrentUser\My\" + $thumbprint) -Force -ErrorAction SilentlyContinue
        }
    }
}
Sign-IfConfigured $exe

# 3. Instalador por usuario
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'installer\build-inno.ps1') -Version $Version
if ($LASTEXITCODE -ne 0) { throw 'Fallo la compilacion del instalador' }
$setup = Join-Path $root "dist\MiniCell-Setup-$Version.exe"
if (-not (Test-Path $setup)) { throw "No se genero $setup" }
Sign-IfConfigured $setup

# 4. Solo la version actual
Get-ChildItem (Join-Path $root 'dist') -Filter 'MiniCell-*.zip' | Where-Object { $_.Name -notlike "*$Version*" } | Remove-Item -Force
Get-ChildItem (Join-Path $root 'dist') -Filter 'MiniExcel*' | Remove-Item -Force -ErrorAction SilentlyContinue
Get-ChildItem (Join-Path $root 'dist') -Filter 'MiniCell-Setup-*.exe' | Where-Object { $_.Name -notlike "*$Version*" } | Remove-Item -Force

# 5. Paquete minimo
$zip = if ($Stable) { Join-Path $root "dist\MiniCell-$Version.zip" } else { Join-Path $root "dist\MiniCell-Beta-$Version.zip" }
if (Test-Path $zip) { Remove-Item $zip -Force }
$tempRoot = [IO.Path]::GetTempPath()
if ([string]::IsNullOrWhiteSpace($tempRoot)) { throw "TEMP no está definido; no se puede preparar el paquete." }
$stage = Join-Path $tempRoot "minicell-$Version"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null
Copy-Item $exe $stage
if (Test-Path ($exe + '.config')) { Copy-Item ($exe + '.config') $stage }
if (Test-Path (Join-Path $root 'dist\Languages')) { Copy-Item (Join-Path $root 'dist\Languages') (Join-Path $stage 'Languages') -Recurse }
foreach ($name in @('LICENSE', 'README.md', 'ESTADO-COMPATIBILIDAD.md', 'INSTALADOR-README.md', 'PRIVACIDAD.md', 'SIGNING.md', 'CHANGELOG.md', 'PENDIENTES-1.0.md')) {
    $path = Join-Path $root $name
    if (Test-Path $path) { Copy-Item $path $stage }
}
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
Remove-Item $stage -Recurse -Force

# 5b. Hashes de los artefactos ya firmados
$hashFile = Join-Path $root 'dist\SHA256SUMS.txt'
$hashLines = @()
foreach ($f in @($exe, $setup, $zip)) {
    $h = (Get-FileHash -Algorithm SHA256 -Path $f).Hash.ToLowerInvariant()
    $hashLines += "$h  $([IO.Path]::GetFileName($f))"
}
Set-Content -Path $hashFile -Value ($hashLines -join "`r`n") -Encoding ASCII

if ($DryRun) {
    Write-Host "DryRun: $zip, $setup y $hashFile listos (sin git ni GitHub)"
    return
}
if (-not $Notes) { $Notes = "Mini Cell $Version" }

# 6. Git
git add src languages PLAN-IDIOMAS.md README.md ESTADO-COMPATIBILIDAD.md INSTALADOR-README.md CHANGELOG.md PRIVACIDAD.md SIGNING.md PENDIENTES-1.0.md FUNCIONES-AUDITORIA.md FUNCIONES-AUDITORIA.tsv MCP.md PENDIENTES.md AUDITORIA-FUNCIONES.md SEGURIDAD.md packaging tests/FunctionMatrix.cs tests/MakeFilterFile.cs tests/CheckFilterLoad.cs tests/ImageProbe.cs tests/McpBridgeProbe.cs release.ps1 build.ps1 .gitignore installer
git add dist/MiniCell.exe
git add -u dist
git add $zip $setup $hashFile
git commit -m "${Version}: release con instalador"
if ($LASTEXITCODE -ne 0) { throw 'git commit fallo' }

$tag = if ($Stable) { "v$Version" } else { "v$Version-beta" }
git tag $tag
if ($LASTEXITCODE -ne 0) { throw "git tag fallo; la etiqueta $tag ya existe o no se pudo crear" }
git push origin main
if ($LASTEXITCODE -ne 0) { throw 'git push main fallo' }
git push origin $tag
if ($LASTEXITCODE -ne 0) { throw 'git push tag fallo' }

# 7. Release
$notesFile = Join-Path $tempRoot "minicell-$Version.md"
Set-Content -Path $notesFile -Value $Notes -Encoding UTF8
$title = if ($Stable) { "Mini Cell $Version" } else { "Mini Cell Beta $Version" }
$releaseArgs = @($tag, $zip, $setup, $exe, $hashFile, '--title', $title, '--notes-file', $notesFile)
if ($Stable) {
    $releaseArgs += '--latest'
} else {
    $releaseArgs += '--prerelease'
    $releaseArgs += '--latest=false'
}
& gh release create @releaseArgs
if ($LASTEXITCODE -ne 0) { throw 'gh release create fallo' }
Remove-Item $notesFile -Force

$description = if ($Stable) { "Mini Cell $Version - hoja de calculo nativa para Windows" } else { "Mini Cell Beta $Version - hoja de calculo nativa para Windows" }
gh repo edit --description $description
Write-Host "Publicado $tag con instalador, zip, ejecutable y SHA256SUMS"
