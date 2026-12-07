param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$version = '0.0.171.0'
$dist = Join-Path $root 'dist'
$layout = Join-Path $env:TEMP ('miniexcel-msix-' + [guid]::NewGuid().ToString('N'))
$sdk = Get-ChildItem (Join-Path $env:USERPROFILE '.nuget\packages\microsoft.windows.sdk.buildtools') -Directory -ErrorAction SilentlyContinue |
    Sort-Object Name -Descending | Select-Object -First 1
if (-not $sdk) { throw 'Instala Microsoft.Windows.SDK.BuildTools (NuGet) para obtener MakeAppx.' }
$tools = Join-Path $sdk.FullName 'bin\10.0.26100.0\x64'
$makeappx = Join-Path $tools 'makeappx.exe'
$signtool = Join-Path $tools 'signtool.exe'
if (-not (Test-Path $makeappx)) { throw "No se encontró MakeAppx en $tools" }
if (-not $SkipBuild) {
    & (Join-Path $root 'build.ps1') -Platform x64
    if ($LASTEXITCODE -ne 0) { throw 'Falló build.ps1 -Platform x64' }
}
New-Item -ItemType Directory -Force -Path $layout, (Join-Path $layout 'Assets') | Out-Null
Copy-Item (Join-Path $root 'dist\MiniExcel.exe') $layout
Copy-Item (Join-Path $root 'packaging\AppxManifest.xml') $layout
Copy-Item (Join-Path $root 'packaging\Assets\*.png') (Join-Path $layout 'Assets')
$unsigned = Join-Path $dist ("MiniExcel-$version-x64-unsigned.msix")
$signed = Join-Path $dist ("MiniExcel-$version-x64.msix")
& $makeappx pack /d $layout /p $unsigned /o
if ($LASTEXITCODE -ne 0) { throw 'MakeAppx falló' }
$pfx = Join-Path $layout 'MiniExcelDev.pfx'
$cer = Join-Path $dist 'MiniExcelDev.cer'
$password = 'MiniExcelDev!'
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=MiniExcelDev' `
    -KeyUsage DigitalSignature -KeyAlgorithm RSA -KeyLength 2048 -HashAlgorithm SHA256 `
    -CertStoreLocation 'Cert:\CurrentUser\My' -FriendlyName 'Mini Excel Dev'
$secure = ConvertTo-SecureString -String $password -Force -AsPlainText
Export-PfxCertificate -Cert $cert -FilePath $pfx -Password $secure | Out-Null
Export-Certificate -Cert $cert -FilePath $cer | Out-Null
Copy-Item $unsigned $signed -Force
& $signtool sign /fd SHA256 /f $pfx /p $password $signed 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'signtool falló; se conserva el MSIX sin firmar.' }
Get-Item $unsigned, $signed, $cer | Select-Object Name, Length
Write-Host "MSIX: $signed"
Remove-Item $layout -Recurse -Force -ErrorAction SilentlyContinue
Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Subject -eq 'CN=MiniExcelDev' } |
    Remove-Item -Force -ErrorAction SilentlyContinue
