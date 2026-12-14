; Instalador completo de Mini Cell (todos los usuarios, requiere administrador).
#ifndef MyAppVersion
#define MyAppVersion "1.0.1"
#endif
#define MyAppName "Mini Cell"
#define MyAppPublisher "JDSEIKA"
#define MyAppExeName "MiniCell.exe"
#define MyAppId "{{8F2C7E51-3F7B-4B9A-BE0C-6D2A71E3F4A1}"

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://github.com/JDSEIKA/mini-cell
AppSupportURL=https://github.com/JDSEIKA/mini-cell
AppUpdatesURL=https://github.com/JDSEIKA/mini-cell/releases
DefaultDirName={autopf}\Mini Cell
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
InfoBeforeFile=..\PRIVACIDAD.md
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=..\dist
OutputBaseFilename=MiniCell-Setup-{#MyAppVersion}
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
VersionInfoDescription=Mini Cell installer
VersionInfoProductName={#MyAppName}

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"; Flags: unchecked

[Files]
Source: "..\dist\MiniCell.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\Languages\*"; DestDir: "{app}\Languages"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\dist\MiniCell.exe.config"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\CHANGELOG.md"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{group}\Mini Cell"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Desinstalar Mini Cell"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Mini Cell"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Abrir Mini Cell"; Flags: nowait postinstall skipifsilent

[Code]
procedure MigrateOldFolder();
var
  OldDir, NewDir, BackupDir: String;
begin
  OldDir := ExpandConstant('{localappdata}\Programs\MiniExcel');
  NewDir := ExpandConstant('{app}');
  if (not DirExists(OldDir)) or (CompareText(OldDir, NewDir) = 0) then exit;

  { La instalación nueva ya debe estar completa antes de tocar la anterior. }
  if not FileExists(NewDir + '\MiniCell.exe') then exit;

  { No copiar el ejecutable ni la configuración antiguos sobre los nuevos.
    Se conserva la carpeta anterior como copia recuperable; si no se puede
    renombrar, se deja intacta y no se borra nada. }
  BackupDir := OldDir + '.pre-migracion';
  if DirExists(BackupDir) then exit;
  if RenameFile(OldDir, BackupDir) then
  begin
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\MiniCell');
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then MigrateOldFolder();
end;
