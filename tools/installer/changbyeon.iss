; ISCC changbyeon.iss        배포용 설치 파일
; ISCC /DDev changbyeon.iss  개발자용 테스트 앱 설치 파일
#define Version "0.1.1"
#ifdef Dev
  #define Title "창변 - 개발자 버전"
  #define Folder "Changbyeon-Dev"
  #define Source "..\..\build\dev"
  #define Id "{{6B0E3C52-6C1B-4B0E-9C0E-2A7D0B7C4D12}"
#else
  #define Title "창변"
  #define Folder "Changbyeon"
  #define Source "..\..\build\windows"
  #define Id "{{2F4D8A17-93B5-4C67-8E51-7C1A5E9B3F60}"
#endif

[Setup]
AppId={#Id}
AppName={#Title}
AppVersion={#Version}
AppVerName={#Title} {#Version}
AppPublisher=은율
AppPublisherURL=https://github.com/EunYool10/Emergency-lights
AppCopyright=Copyright (c) 2026 EunYool10 and contributors
VersionInfoVersion={#Version}
DefaultDirName={autopf}\{#Folder}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
UninstallDisplayIcon={app}\Changbyeon.exe
OutputDir=..\..\build\setup
OutputBaseFilename={#Folder}-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"

[InstallDelete]
Type: filesandordirs; Name: "{app}\Changbyeon_Data"

[Files]
Source: "{#Source}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\{#Title}"; Filename: "{app}\Changbyeon.exe"
Name: "{autodesktop}\{#Title}"; Filename: "{app}\Changbyeon.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Changbyeon.exe"; Description: "{cm:LaunchProgram,{#Title}}"; Flags: nowait postinstall skipifsilent
