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
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$out = Join-Path $root "dist\MiniExcel-Setup-$Version.exe"
$args = @('/nologo','/target:winexe','/platform:anycpu','/optimize+','/codepage:65001',
    ('/out:' + $out),
    '/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',
    '/resource:dist\MiniExcel.exe,MiniExcelPayload.exe')
$icon = Join-Path $root 'assets\app.ico'
if (Test-Path $icon) { $args += ('/win32icon:' + $icon) }
$args += (Join-Path $PSScriptRoot 'Setup.cs')
& $csc $args
if ($LASTEXITCODE -ne 0) { throw "csc fallo con $LASTEXITCODE" }
Write-Host "Instalador: $out"