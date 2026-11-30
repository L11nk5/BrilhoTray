#ifndef AppVersion
  #define AppVersion "1.1.0"
#endif

#define AppName "BrilhoTray"
#define AppExeName "BrilhoTray.exe"

[Setup]
AppId={{4ECF7F90-D8DE-4E77-A4B1-58A7C1B6F24A}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=BrilhoTray contributors
AppCopyright=Copyright (C) 2026 BrilhoTray contributors
AppMutex=Local\BrilhoTray
DefaultDirName={localappdata}\Programs\BrilhoTray
DefaultGroupName=BrilhoTray
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=BrilhoTray-Setup-{#AppVersion}
UninstallDisplayName=BrilhoTray
UninstallDisplayIcon={app}\{#AppExeName}
CloseApplications=yes
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupLogging=yes
SetupIconFile=..\src\BrilhoTray\Resources\BrilhoTray.ico
VersionInfoVersion={#AppVersion}
VersionInfoCompany=BrilhoTray contributors
VersionInfoDescription=Instalador do BrilhoTray
VersionInfoProductName=BrilhoTray
LanguageDetectionMethod=uilanguage

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "startup"; Description: "Iniciar o BrilhoTray com o Windows"; Flags: unchecked
Name: "desktopicon"; Description: "Criar atalho na área de trabalho"; Flags: unchecked

[Files]
Source: "..\work\publish\{#AppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.pt-BR.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\BrilhoTray"; Filename: "{app}\{#AppExeName}"
Name: "{userstartup}\BrilhoTray"; Filename: "{app}\{#AppExeName}"; Tasks: startup
Name: "{autodesktop}\BrilhoTray"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Abrir o BrilhoTray"; Flags: postinstall nowait skipifsilent

