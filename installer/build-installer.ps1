param(
    [string]$Configuration = 'Release',
    [string]$Version = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

if (-not $Version) {
    $assembly = Join-Path $root 'src\AssemblyInfo.cs'
    $text = Get-Content $assembly -Raw
    $match = [regex]::Match($text, 'AssemblyFileVersion\("(\d+\.\d+\.\d+)')
    if (-not $match.Success) { throw 'No se pudo leer la version de src\AssemblyInfo.cs' }
    $Version = $match.Groups[1].Value
}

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
if (-not $iscc -or -not (Test-Path $iscc)) {
    throw 'No se encontro ISCC.exe. Instala Inno Setup 6 (winget install JRSoftware.InnoSetup) o define INNO_SETUP_ISCC.'
}

& $iscc "/DMyAppVersion=$Version" (Join-Path $PSScriptRoot 'MiniExcel.iss')
if ($LASTEXITCODE -ne 0) { throw "ISCC fallo con codigo $LASTEXITCODE" }
Write-Host "Instalador: $(Join-Path $root "dist\MiniExcel-Setup-$Version.exe")"
