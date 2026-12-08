param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$Notes = '',
    [switch]$DryRun
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location $root

if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version invalida: $Version (usa x.y.z)" }

# 1. Version enAssemblyInfo y cinta
$assembly = Join-Path $root 'src\AssemblyInfo.cs'
$text = Get-Content $assembly -Raw
$text = [regex]::Replace($text, 'AssemblyVersion\("\d+\.\d+\.\d+\.\d+"\)', "AssemblyVersion(`"$Version.0`")")
$text = [regex]::Replace($text, 'AssemblyFileVersion\("\d+\.\d+\.\d+\.\d+"\)', "AssemblyFileVersion(`"$Version.0`")")
Set-Content -Path $assembly -Value $text -Encoding UTF8

$ribbon = Join-Path $root 'src\Ribbon.cs'
if (Test-Path $ribbon) {
    $ribbonText = Get-Content $ribbon -Raw
    $ribbonText = [regex]::Replace($ribbonText, 'Beta \d+\.\d+\.\d+', "Beta $Version")
    Set-Content -Path $ribbon -Value $ribbonText -Encoding UTF8
}

# 2. Compilar y probar
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'build.ps1')
if ($LASTEXITCODE -ne 0) { throw 'La compilacion o las pruebas fallaron' }

$exe = Join-Path $root 'dist\MiniExcel.exe'
if (-not (Test-Path $exe)) { throw 'No se genero dist\MiniExcel.exe' }

# 3. Instalador
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'installer\build-installer.ps1') -Version $Version
if ($LASTEXITCODE -ne 0) { throw 'Fallo la compilacion del instalador' }
$setup = Join-Path $root "dist\MiniExcel-Setup-$Version.exe"
if (-not (Test-Path $setup)) { throw "No se genero $setup" }

# 4. Solo la version actual: retirar zips e instaladores anteriores
Get-ChildItem (Join-Path $root 'dist') -Filter 'MiniExcel-Beta-*.zip' | Where-Object { $_.Name -notlike "*$Version*" } | Remove-Item -Force
Get-ChildItem (Join-Path $root 'dist') -Filter 'MiniExcel-Setup-*.exe' | Where-Object { $_.Name -notlike "*$Version*" } | Remove-Item -Force

# 5. Paquete minimo de descarga
$zip = Join-Path $root "dist\MiniExcel-Beta-$Version.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
$stage = Join-Path $env:TEMP "miniexcel-$Version"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null
Copy-Item $exe $stage
foreach ($name in @('LICENSE', 'README.md', 'ESTADO-COMPATIBILIDAD.md', 'INSTALADOR-README.md')) {
    $path = Join-Path $root $name
    if (Test-Path $path) { Copy-Item $path $stage }
}
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
Remove-Item $stage -Recurse -Force

if ($DryRun) {
    Write-Host "DryRun: $zip y $setup listos (sin git ni GitHub)"
    return
}

if (-not $Notes) { $Notes = "Mini Excel Beta $Version" }

# 6. Git: commit con binarios actuales y etiqueta
git add src README.md ESTADO-COMPATIBILIDAD.md INSTALADOR-README.md .gitignore installer
git add dist/MiniExcel.exe
git add $zip
git add $setup
git commit -m "${Version}: release con instalador"
if ($LASTEXITCODE -ne 0) { throw 'git commit fallo' }

git tag "v$Version-beta"
git push origin main
if ($LASTEXITCODE -ne 0) { throw 'git push main fallo' }
git push origin "v$Version-beta"
if ($LASTEXITCODE -ne 0) { throw 'git push tag fallo' }

# 7. Release con instalador, zip y ejecutable
$notesFile = Join-Path $env:TEMP "miniexcel-$Version.md"
Set-Content -Path $notesFile -Value $Notes -Encoding UTF8
gh release create "v$Version-beta" $zip $setup $exe --title "Mini Excel Beta $Version" --notes-file $notesFile --latest
if ($LASTEXITCODE -ne 0) { throw 'gh release create fallo' }
Remove-Item $notesFile -Force

Write-Host "Publicado v$Version-beta con instalador, zip y ejecutable"
