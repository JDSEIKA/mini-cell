# Compila Mini Cell con el compilador de .NET Framework incluido en Windows.
param([string]$Platform = 'anycpu')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) { throw 'No se encontró csc.exe de .NET Framework 4.x.' }

New-Item -ItemType Directory -Force -Path (Join-Path $root 'dist') | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $root 'tests\bin') | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $root 'dist\Languages') | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $root 'tests\bin\Languages') | Out-Null
$languageSource = Join-Path $root 'Languages'
if (Test-Path $languageSource) {
    Copy-Item (Join-Path $languageSource '*') (Join-Path $root 'dist\Languages') -Recurse -Force
    Copy-Item (Join-Path $languageSource '*') (Join-Path $root 'tests\bin\Languages') -Recurse -Force
}

$common = @(
    '/nologo', '/codepage:65001', '/optimize+', ('/platform:' + $Platform), '/debug-',
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
    '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll',
    '/r:System.Xml.dll', '/r:System.Xml.Linq.dll', '/r:System.Security.dll', '/r:System.Numerics.dll', '/r:System.Web.Extensions.dll'
)

$testCulture = Join-Path $root 'tests\TestCulture.cs'

$src = Get-ChildItem (Join-Path $root 'src\*.cs') |
    Where-Object { $_.Name -ne 'SelfTest.cs' } |
    Sort-Object Name | ForEach-Object { $_.FullName }
$exe = Join-Path $root 'dist\MiniCell.exe'
$configSource = Join-Path $root 'src\app.config'
if (Test-Path $configSource) { Copy-Item $configSource ($exe + '.config') -Force }
$args = @('/target:winexe', ('/out:' + $exe), ('/win32icon:' + (Join-Path $root 'assets\app.ico')),
          ('/win32manifest:' + (Join-Path $root 'assets\app.manifest'))) + $common + $src
Write-Host 'Compilando MiniCell.exe...'
& $csc $args
if ($LASTEXITCODE -ne 0) { throw "La compilación falló (código $LASTEXITCODE)." }

$testFiles = @('Model.cs', 'Diagnostics.cs', 'DateInput.cs', 'CellStore.cs', 'Calculation.cs', 'FormulaEngine.cs', 'Undo.cs', 'OdsIO.cs', 'Functions.cs', 'Functions.Lookup.cs', 'Stats.cs', 'Dynamic.cs', 'Extra.cs', 'Db.cs', 'Eng.cs', 'More3.cs', 'More4.cs', 'More5.cs', 'More6.cs', 'Pdf.cs', 'PdfExport.cs', 'PdfDialog.cs', 'Help.cs', 'More7.cs', 'More8.cs', 'More9.cs', 'More10.cs', 'TrueType.cs', 'Arabic.cs', 'Actions.cs',  'ActionDialog.cs',  'FunctionHelp.cs', 'Trig.cs', 'Complex.cs', 'Pivot.cs', 'PivotCalc.cs', 'PivotWriter.cs', 'UpdateService.cs', 'ConditionalFormatting.cs', 'TableFormatting.cs', 'FileIO.cs', 'AtomicIO.cs', 'SafeXml.cs', 'ByteReader.cs', 'Ole2.cs', 'XlsIO.cs', 'XlsFormula.cs', 'XlsxIO.cs', 'XlsxIO.Metadata.cs', 'XlsxIO.FormulaExport.cs', 'ImageWriter.cs', 'PasswordProtection.cs', 'XlsxEncryption.cs', 'CfbReader.cs', 'OdsEncryption.cs', 'Compatibility.cs', 'Charts.cs', 'Localization.cs', 'DataTools.cs', 'SelfTest.cs') |
    ForEach-Object { Join-Path $root ('src\' + $_) }
$testMain = Join-Path $root 'tests\TestMain.cs'
$testExe = Join-Path $root 'tests\bin\MiniCell.Tests.exe'
$targs = @('/target:exe', ('/out:' + $testExe)) + $common + $testFiles + @($testCulture, $testMain)
Write-Host 'Compilando pruebas del motor...'
& $csc $targs
if ($LASTEXITCODE -ne 0) { throw "Las pruebas no compilaron (código $LASTEXITCODE)." }
Write-Host 'Ejecutando pruebas del motor...'
& $testExe
if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas del motor (código $LASTEXITCODE)." }

$basicTestFiles = @('Model.cs', 'Diagnostics.cs', 'DateInput.cs', 'CellStore.cs', 'Calculation.cs', 'FormulaEngine.cs', 'Undo.cs', 'Functions.cs', 'Functions.Lookup.cs', 'Stats.cs', 'Dynamic.cs', 'Extra.cs', 'Db.cs', 'Eng.cs', 'More3.cs', 'More4.cs', 'More5.cs', 'More6.cs', 'Pdf.cs', 'PdfExport.cs', 'PdfDialog.cs', 'Help.cs', 'More7.cs', 'More8.cs', 'More9.cs', 'More10.cs', 'TrueType.cs', 'Arabic.cs', 'Actions.cs',  'ActionDialog.cs',  'FunctionHelp.cs', 'Trig.cs', 'Complex.cs', 'Pivot.cs', 'PivotCalc.cs', 'PivotWriter.cs', 'UpdateService.cs', 'ConditionalFormatting.cs', 'TableFormatting.cs', 'Charts.cs', 'Localization.cs') |
    ForEach-Object { Join-Path $root ('src\' + $_) }
$basicTestExe = Join-Path $root 'tests\bin\BasicCompatProbe.exe'
$bargs = @('/target:exe', ('/out:' + $basicTestExe), '/main:BasicCompatProbe') + $common +
    $basicTestFiles + @($testCulture, (Join-Path $root 'tests\BasicCompatProbe.cs'))
Write-Host 'Compilando y ejecutando pruebas de compatibilidad básica...'
& $csc $bargs
if ($LASTEXITCODE -ne 0) { throw "Las pruebas de compatibilidad no compilaron (código $LASTEXITCODE)." }
& $basicTestExe
if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas de compatibilidad (código $LASTEXITCODE)." }

$modernExe = Join-Path $root 'tests\bin\ModernFunctionsProbe.exe'
$margs = @('/target:exe', ('/out:' + $modernExe), '/main:ModernFunctionsProbe') + $common +
    $basicTestFiles + @($testCulture, (Join-Path $root 'tests\ModernFunctionsProbe.cs'))
Write-Host 'Compilando y ejecutando pruebas de funciones modernas...'
& $csc $margs
if ($LASTEXITCODE -ne 0) { throw "Las pruebas modernas no compilaron (código $LASTEXITCODE)." }
& $modernExe
if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas modernas (código $LASTEXITCODE)." }

$xlsCompatExe = Join-Path $root 'tests\bin\XlsNamesSharedTest.exe'
$xlsCompatArgs = @('/target:exe', ('/out:' + $xlsCompatExe), '/main:XlsNamesSharedTest') + $common +
    $src + @($testCulture, (Join-Path $root 'tests\XlsNamesSharedTest.cs'))
Write-Host 'Compilando y ejecutando pruebas de nombres/fórmulas .xls...'
& $csc $xlsCompatArgs
if ($LASTEXITCODE -ne 0) { throw "Las pruebas .xls no compilaron (código $LASTEXITCODE)." }
& $xlsCompatExe (Join-Path $root 'tests\corpus\shared_formulas.xls') (Join-Path $root 'tests\corpus\StringContinueRecords.xls')
if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas .xls (código $LASTEXITCODE)." }

$mcpExe = Join-Path $root 'tests\bin\McpBridgeProbe.exe'
$mcpArgs = @('/target:exe', ('/out:' + $mcpExe), '/main:McpBridgeProbe') + $common +
    $src + @($testCulture, (Join-Path $root 'tests\McpBridgeProbe.cs'))
Write-Host 'Compilando y ejecutando prueba E2E del puente MCP...'
& $csc $mcpArgs
if ($LASTEXITCODE -ne 0) { throw 'La prueba MCP no compiló (código $LASTEXITCODE).' }
& $mcpExe
if ($LASTEXITCODE -ne 0) { throw 'Falló la prueba E2E del puente MCP (código $LASTEXITCODE).' }
$warningExe = Join-Path $root 'tests\bin\WarningProbe.exe'
$warningArgs = @('/target:exe', ('/out:' + $warningExe), '/main:WarningProbe') + $common +
    $src + @($testCulture, (Join-Path $root 'tests\WarningProbe.cs'))
Write-Host 'Compilando y ejecutando pruebas de avisos de compatibilidad...'
& $csc $warningArgs
if ($LASTEXITCODE -ne 0) { throw "Las pruebas de avisos no compilaron (código $LASTEXITCODE)." }
& $warningExe (Join-Path $root 'tests\bin\advanced.xlsx') (Join-Path $root 'tests\corpus\StringContinueRecords.xls')
if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas de avisos (código $LASTEXITCODE)." }

$printExe = Join-Path $root 'tests\bin\PrintProbe.exe'
$printArgs = @('/target:exe', ('/out:' + $printExe), '/main:PrintProbe') + $common +
    $src + @($testCulture, (Join-Path $root 'tests\PrintProbe.cs'))
Write-Host 'Compilando y ejecutando pruebas de impresión...'
& $csc $printArgs
if ($LASTEXITCODE -ne 0) { throw "Las pruebas de impresión no compilaron (código $LASTEXITCODE)." }
& $printExe
if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas de impresión (código $LASTEXITCODE)." }

$chartExe = Join-Path $root 'tests\bin\ChartProbe.exe'
$chartArgs = @('/target:exe', ('/out:' + $chartExe), '/main:ChartProbe') + $common +
    $src + @($testCulture, (Join-Path $root 'tests\ChartProbe.cs'))
Write-Host 'Compilando y ejecutando pruebas de gráficos...'
& $csc $chartArgs
if ($LASTEXITCODE -ne 0) { throw "Las pruebas de gráficos no compilaron (código $LASTEXITCODE)." }
& $chartExe
if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas de gráficos (código $LASTEXITCODE)." }

$replaceExe = Join-Path $root 'tests\bin\ReplaceProbe.exe'
$replaceArgs = @('/target:exe', ('/out:' + $replaceExe), '/main:ReplaceProbe') + $common +
    $src + @($testCulture, (Join-Path $root 'tests\ReplaceProbe.cs'))
Write-Host 'Compilando y ejecutando pruebas de buscar y reemplazar...'
& $csc $replaceArgs
if ($LASTEXITCODE -ne 0) { throw "Las pruebas de reemplazo no compilaron (código $LASTEXITCODE)." }
& $replaceExe
if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas de reemplazo (código $LASTEXITCODE)." }

$featureExe = Join-Path $root 'tests\bin\FeatureProbe.exe'
$featureArgs = @('/target:exe', ('/out:' + $featureExe), '/main:P') + $common +
    $src + @($testCulture, (Join-Path $root 'tests\FeatureProbe.cs'))
Write-Host 'Compilando y ejecutando pruebas de validación y strict...'
& $csc $featureArgs
if ($LASTEXITCODE -ne 0) { throw "Las pruebas de validación/strict no compilaron (código $LASTEXITCODE)." }
& $featureExe
if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas de validación/strict (código $LASTEXITCODE)." }

$gridTestFiles = @('Theme.cs', 'SheetGrid.cs', 'SheetGrid.Paint.cs', 'Model.cs', 'Diagnostics.cs', 'DateInput.cs', 'CellStore.cs', 'Calculation.cs', 'FormulaEngine.cs', 'Undo.cs', 'Functions.cs', 'Functions.Lookup.cs', 'Stats.cs', 'Dynamic.cs', 'Extra.cs', 'Db.cs', 'Eng.cs', 'More3.cs', 'More4.cs', 'More5.cs', 'More6.cs', 'Pdf.cs', 'PdfExport.cs', 'PdfDialog.cs', 'Help.cs', 'More7.cs', 'More8.cs', 'More9.cs', 'More10.cs', 'TrueType.cs', 'Arabic.cs', 'Actions.cs',  'ActionDialog.cs',  'FunctionHelp.cs', 'Trig.cs', 'Complex.cs', 'Pivot.cs', 'PivotCalc.cs', 'PivotWriter.cs', 'UpdateService.cs', 'ConditionalFormatting.cs', 'TableFormatting.cs', 'Charts.cs', 'Localization.cs', 'DataTools.cs') |
    ForEach-Object { Join-Path $root ('src\' + $_) }
$gridTestExe = Join-Path $root 'tests\bin\GridLogicTest.exe'
$gargs = @('/target:exe', ('/out:' + $gridTestExe), '/r:System.Windows.Forms.dll') + $common + $gridTestFiles + @($testCulture, (Join-Path $root 'tests\GridLogicTest.cs'))
Write-Host 'Compilando y ejecutando pruebas de la cuadrícula...'
& $csc $gargs
if ($LASTEXITCODE -ne 0) { throw "Las pruebas de cuadrícula no compilaron (código $LASTEXITCODE)." }
& $gridTestExe
if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas de cuadrícula (código $LASTEXITCODE)." }

$auditFiles = @('Theme.cs', 'SheetGrid.cs', 'SheetGrid.Paint.cs', 'Model.cs', 'Diagnostics.cs', 'DateInput.cs', 'CellStore.cs', 'Calculation.cs', 'FormulaEngine.cs', 'Undo.cs', 'OdsIO.cs', 'Functions.cs', 'Functions.Lookup.cs', 'Stats.cs', 'Dynamic.cs', 'Extra.cs', 'Db.cs', 'Eng.cs', 'More3.cs', 'More4.cs', 'More5.cs', 'More6.cs', 'Pdf.cs', 'PdfExport.cs', 'PdfDialog.cs', 'Help.cs', 'More7.cs', 'More8.cs', 'More9.cs', 'More10.cs', 'TrueType.cs', 'Arabic.cs', 'Actions.cs',  'ActionDialog.cs',  'FunctionHelp.cs', 'Trig.cs', 'Complex.cs', 'Pivot.cs', 'PivotCalc.cs', 'PivotWriter.cs', 'UpdateService.cs', 'ConditionalFormatting.cs', 'TableFormatting.cs',
    'FileIO.cs', 'AtomicIO.cs', 'SafeXml.cs', 'ByteReader.cs', 'Ole2.cs', 'XlsIO.cs', 'XlsFormula.cs', 'XlsxIO.cs', 'XlsxIO.Metadata.cs', 'XlsxIO.FormulaExport.cs', 'ImageWriter.cs', 'PasswordProtection.cs', 'XlsxEncryption.cs', 'CfbReader.cs', 'OdsEncryption.cs', 'Compatibility.cs', 'Charts.cs', 'Localization.cs', 'DataTools.cs') |
    ForEach-Object { Join-Path $root ('src\' + $_) }
$auditExe = Join-Path $root 'tests\bin\AuditRegressionTest.exe'
$aargs = @('/target:exe', ('/out:' + $auditExe), '/main:AuditRegressionTest') + $common +
    $auditFiles + @($testCulture, (Join-Path $root 'tests\AuditRegressionTest.cs'))
Write-Host 'Compilando y ejecutando pruebas de regresión...'
& $csc $aargs
if ($LASTEXITCODE -ne 0) { throw "Las pruebas de regresión no compilaron (código $LASTEXITCODE)." }
& $auditExe
if ($LASTEXITCODE -ne 0) { throw "Fallaron las pruebas de regresión (código $LASTEXITCODE)." }

$undoExe = Join-Path $root 'tests\bin\UndoViewProbe.exe'
$uargs = @('/target:exe', ('/out:' + $undoExe), '/main:UndoViewProbe') + $common +
    $src + @($testCulture, (Join-Path $root 'tests\UndoViewProbe.cs'))
Write-Host 'Compilando y ejecutando prueba de deshacer...'
& $csc $uargs
if ($LASTEXITCODE -ne 0) { throw "La prueba de deshacer no compiló (código $LASTEXITCODE)." }
& $undoExe
if ($LASTEXITCODE -ne 0) { throw "Falló la prueba de deshacer (código $LASTEXITCODE)." }

$exeInfo = Get-Item $exe
Write-Host ("Listo: {0} ({1:N0} bytes)" -f $exeInfo.FullName, $exeInfo.Length)

