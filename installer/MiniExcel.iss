; Instalador completo de Mini Excel (todos los usuarios, requiere administrador).
#ifndef MyAppVersion
#define MyAppVersion "1.0.1"
#endif
#define MyAppName "Mini Excel"
#define MyAppPublisher "JDSEIKA"
#define MyAppExeName "MiniExcel.exe"
#define MyAppId "{{8F2C7E51-3F7B-4B9A-BE0C-6D2A71E3F4A1}"

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://github.com/JDSEIKA/mini-excel
AppSupportURL=https://github.com/JDSEIKA/mini-excel
AppUpdatesURL=https://github.com/JDSEIKA/mini-excel/releases
DefaultDirName={autopf}\Mini Excel
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
InfoBeforeFile=..\PRIVACIDAD.md
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=..\dist
OutputBaseFilename=MiniExcel-Setup-{#MyAppVersion}
SetupIconFile=..\assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=no
RestartApplications=no
VersionInfoVersion={#MyAppVersion}.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription=Mini Excel installer
VersionInfoProductName={#MyAppName}

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"; Flags: unchecked

[Files]
Source: "..\dist\MiniExcel.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\MiniExcel.exe.config"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\CHANGELOG.md"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{group}\Mini Excel"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Desinstalar Mini Excel"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Mini Excel"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Abrir Mini Excel"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"
