param([string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$iscc = $env:INNO_SETUP_ISCC
if (-not $iscc) {
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
    )
    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) { $iscc = $candidate; break }
    }
}
if (-not $iscc -or -not (Test-Path $iscc)) { throw 'No se encontró ISCC.exe. Instala Inno Setup 6 o define INNO_SETUP_ISCC.' }
& $iscc (Join-Path $PSScriptRoot 'MiniExcel.iss')
if ($LASTEXITCODE -ne 0) { throw "ISCC falló con código $LASTEXITCODE" }
Write-Host "Instalador: $(Join-Path $root 'dist\MiniExcel-Setup-0.0.172.exe')"
