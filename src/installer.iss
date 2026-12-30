; Qurasdirici: admin icazesi istemir, proqram %LOCALAPPDATA%\Programs\DiskTemizle qovluguna qurulur
; (yeniləmə həmin yerdəki exe-ni dəyişə bilsin deyə)
#define Exe "..\DiskTemizle.exe"
#define Ver GetVersionNumbersString(Exe)

[Setup]
AppId={{B7A1C0E4-5D3F-4B9A-9C1E-2F6D8A4E7310}
AppName=Disk Təmizləyici
AppVersion={#Ver}
AppPublisher=IsmayilovKenan
AppPublisherURL=https://github.com/IsmayilovKenan/DiskTemizle
VersionInfoVersion={#Ver}
DefaultDirName={localappdata}\Programs\DiskTemizle
PrivilegesRequired=lowest
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
OutputDir=..
OutputBaseFilename=DiskTemizle-Setup
SetupIconFile=app.ico
UninstallDisplayIcon={app}\DiskTemizle.exe
UninstallDisplayName=Disk Təmizləyici
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"

[Files]
Source: "{#Exe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Disk Təmizləyici"; Filename: "{app}\DiskTemizle.exe"
Name: "{autodesktop}\Disk Təmizləyici"; Filename: "{app}\DiskTemizle.exe"

[Run]
Filename: "{app}\DiskTemizle.exe"; Description: "{cm:LaunchProgram,Disk Təmizləyici}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{app}\DiskTemizle.exe.old"
Type: files; Name: "{app}\DiskTemizle.exe.new"
