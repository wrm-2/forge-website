; FORGE installer smoke test — installs one harmless text file.
; This is intentionally separate from the future production engine installer.

#define AppName "FORGE Installer Test"
#define AppVersion "0.1.0-test"
#define AppVersionNumeric "0.1.0.0"
#define AppId "B9A4D22C-0B53-4F8C-91D7-8DB8E1C5A744"

[Setup]
AppId={{#AppId}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=FORGE Project
DefaultDirName={localappdata}\Programs\FORGE-Test
DefaultGroupName=FORGE Test
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\downloads
OutputBaseFilename=FORGE-Test-Setup-0.1.0-test-Windows-x64
SetupLogging=yes
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName=FORGE Installer Test (0.1.0-test)
UninstallDisplayIcon={uninstallexe}
Uninstallable=yes
UsePreviousAppDir=yes
CloseApplications=no
RestartApplications=no
DisableDirPage=no
AlwaysRestart=no
VersionInfoCompany=FORGE Project
VersionInfoDescription=FORGE installer test package
VersionInfoProductName=FORGE Installer Test
VersionInfoProductVersion={#AppVersionNumeric}
VersionInfoVersion={#AppVersionNumeric}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
WelcomeLabel1=Welcome to FORGE Installer Test
WelcomeLabel2=This test package installs a harmless FORGE test file.%n%nIt does not install the game engine or editor.
SelectDirLabel3=Choose where the FORGE test file should be installed.
SelectDirBrowseLabel=To choose another folder, click Browse.
FinishedHeadingLabel=FORGE installer test completed
FinishedLabel=The FORGE test file was installed successfully.

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "payload\FORGE-Installer-Test.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\FORGE Test\Open installer test file"; Filename: "{app}\FORGE-Installer-Test.txt"; WorkingDir: "{app}"
Name: "{autodesktop}\FORGE Installer Test"; Filename: "{app}\FORGE-Installer-Test.txt"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\FORGE-Installer-Test.txt"; Description: "Open the installed test file"; Flags: postinstall shellexec skipifsilent unchecked
