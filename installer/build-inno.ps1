param([string]$Version = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
if (-not $Version) {
    $text = Get-Content (Join-Path $root 'src\AssemblyInfo.cs') -Raw
    $m = [regex]::Match($text, 'AssemblyFileVersion\("(\d+\.\d+\.\d+)')
    if (-not $m.Success) { throw 'No se pudo leer la version.' }
    $Version = $m.Groups[1].Value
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
    throw 'No se encontro ISCC.exe. Instala Inno Setup 6 (winget install JRSoftware.InnoSetup).'
}
& $iscc "/DMyAppVersion=$Version" (Join-Path $PSScriptRoot 'MiniExcel.iss')
if ($LASTEXITCODE -ne 0) { throw "ISCC fallo con codigo $LASTEXITCODE" }
Write-Host "Instalador: $(Join-Path $root "dist\MiniExcel-Setup-$Version.exe")"
