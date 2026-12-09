param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$assembly = Get-Content (Join-Path $root 'src\AssemblyInfo.cs') -Raw
$match = [regex]::Match($assembly, 'AssemblyFileVersion\("(\d+\.\d+\.\d+)')
if (-not $match.Success) { throw 'No se pudo leer la versión de AssemblyInfo.cs.' }
$fileVersion = $match.Groups[1].Value
$version = $fileVersion + '.0'
$dist = Join-Path $root 'dist'
$layout = Join-Path $env:TEMP ('minicell-msix-' + [guid]::NewGuid().ToString('N'))
$sdkRoot = $env:MCEX_SDK_BUILDTOOLS
if (-not $sdkRoot -or -not (Test-Path $sdkRoot)) {
    $sdk = Get-ChildItem (Join-Path $env:USERPROFILE '.nuget\packages\microsoft.windows.sdk.buildtools') -Directory -ErrorAction SilentlyContinue |
        Sort-Object Name -Descending | Select-Object -First 1
    if (-not $sdk) { throw 'Instala Microsoft.Windows.SDK.BuildTools (NuGet) o define MCEX_SDK_BUILDTOOLS.' }
    $sdkRoot = $sdk.FullName
}
$makeappx = Get-ChildItem $sdkRoot -Filter makeappx.exe -Recurse -File |
    Where-Object { $_.FullName -match '\\x64\\' } | Sort-Object FullName -Descending | Select-Object -First 1
$signtool = Get-ChildItem $sdkRoot -Filter signtool.exe -Recurse -File |
    Where-Object { $_.FullName -match '\\x64\\' } | Sort-Object FullName -Descending | Select-Object -First 1
if (-not $makeappx -or -not $signtool) { throw "No se encontraron MakeAppx/SignTool en $sdkRoot" }
if (-not $SkipBuild) {
    & (Join-Path $root 'build.ps1') -Platform x64
    if ($LASTEXITCODE -ne 0) { throw 'Falló build.ps1 -Platform x64' }
}
Get-ChildItem $dist -Filter 'MiniCell-*-x64*.msix' -File -ErrorAction SilentlyContinue | Remove-Item -Force
New-Item -ItemType Directory -Force -Path $layout, (Join-Path $layout 'Assets') | Out-Null
Copy-Item (Join-Path $root 'dist\MiniCell.exe') $layout
$manifest = Get-Content (Join-Path $root 'packaging\AppxManifest.xml') -Raw
$manifest = [regex]::Replace($manifest, '(<Identity[^>]*?Version=")[^"]*(")', '${1}' + $version + '${2}')
Set-Content -Path (Join-Path $layout 'AppxManifest.xml') -Value $manifest -Encoding UTF8
Copy-Item (Join-Path $root 'packaging\Assets\*.png') (Join-Path $layout 'Assets')
$unsigned = Join-Path $dist ("MiniCell-$fileVersion-x64-unsigned.msix")
$signed = Join-Path $dist ("MiniCell-$fileVersion-x64.msix")
$pfx = Join-Path $layout 'MiniCellDev.pfx'
$cer = Join-Path $dist 'MiniCellDev.cer'
$cert = $null
& $makeappx.FullName pack /d $layout /p $unsigned /o
if ($LASTEXITCODE -ne 0) { throw 'MakeAppx falló' }

try {
    # La contraseña del PFX es por ejecución; nunca se fija en el repositorio.
    $password = if ($env:MCEX_MSIX_PFX_PASSWORD) { $env:MCEX_MSIX_PFX_PASSWORD } else { [guid]::NewGuid().ToString('N') }
    $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=MiniCellDev' `
        -KeyUsage DigitalSignature -KeyAlgorithm RSA -KeyLength 2048 -HashAlgorithm SHA256 `
        -CertStoreLocation 'Cert:\CurrentUser\My' -FriendlyName 'Mini Cell Dev'
    $secure = ConvertTo-SecureString -String $password -Force -AsPlainText
    Export-PfxCertificate -Cert $cert -FilePath $pfx -Password $secure | Out-Null
    Export-Certificate -Cert $cert -FilePath $cer | Out-Null
    Copy-Item $unsigned $signed -Force
    & $signtool.FullName sign /fd SHA256 /f $pfx /p $password $signed 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'signtool falló; se conserva el MSIX sin firmar.' }
    Remove-Item $unsigned -Force -ErrorAction SilentlyContinue
    Get-Item $signed, $cer | Select-Object Name, Length
    Write-Host "MSIX: $signed"
}
finally {
    Remove-Item $layout -Recurse -Force -ErrorAction SilentlyContinue
    if ($cert) {
        Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Thumbprint -eq $cert.Thumbprint } |
            Remove-Item -Force -ErrorAction SilentlyContinue
    }
}
