; FORGE Windows desktop installer — per-user installation.
; Installs the self-contained FORGE desktop application.

#define AppName "FORGE"
#define AppVersion "0.1.3-preview"

[Setup]
AppId={{A3C7E2D1-9B84-4F60-9D7C-2D9E0B6A31F4}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=FORGE Project
DefaultDirName={localappdata}\Programs\FORGE
DefaultGroupName=FORGE
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\..\dist
OutputBaseFilename=FORGE-Setup-0.1.3-preview-Windows-x64
SetupIconFile=..\Assets\forge.ico
UninstallDisplayName=FORGE (0.1.3 Preview)
UninstallDisplayIcon={app}\FORGE.exe
Uninstallable=yes
UsePreviousAppDir=yes
UsePreviousTasks=yes
DisableDirPage=no
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
SetupLogging=yes
CloseApplications=yes
CloseApplicationsFilter=FORGE.exe
RestartApplications=no
AlwaysRestart=no
VersionInfoCompany=FORGE Project
VersionInfoDescription=FORGE Windows desktop preview installer
VersionInfoProductName=FORGE
VersionInfoProductVersion=0.1.3.0
VersionInfoVersion=0.1.3.0

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
WelcomeLabel1=Welcome to FORGE
WelcomeLabel2=Setup will install FORGE on this computer.%n%nA desktop shortcut will be created, and you can launch FORGE when setup finishes.
SelectDirLabel3=Choose where FORGE should be installed.
SelectDirBrowseLabel=To choose another folder, click Browse.
FinishedHeadingLabel=FORGE is ready
FinishedLabel=FORGE has been installed successfully.

[Tasks]
; No "unchecked" flag: desktop shortcut is checked by default.
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.pdb"

[Icons]
Name: "{autoprograms}\FORGE\FORGE"; Filename: "{app}\FORGE.exe"; WorkingDir: "{app}"; IconFilename: "{app}\FORGE.exe"
Name: "{autodesktop}\FORGE"; Filename: "{app}\FORGE.exe"; WorkingDir: "{app}"; IconFilename: "{app}\FORGE.exe"; Tasks: desktopicon

[Run]
; The Finish-page checkbox is checked by default; users may clear it if desired.
Filename: "{app}\FORGE.exe"; WorkingDir: "{app}"; Description: "Launch FORGE"; Flags: postinstall nowait skipifsilent
