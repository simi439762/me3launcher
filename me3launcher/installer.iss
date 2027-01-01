[Setup]
AppName=me3 Launcher
AppVersion=1.0.0
AppPublisher=Me3Launcher
; ご指定の AppData\Local\me3Launcher に管理者権限なしでインストールする設定
DefaultDirName={localappdata}\me3Launcher
DefaultGroupName=me3 Launcher
PrivilegesRequired=lowest
OutputDir=InstallerOutput
OutputBaseFilename=me3Launcher_Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Visual Studio の「発行」で出力されたフォルダの中身をすべて同梱
Source: "C:\Users\simi\source\repos\me3launcher\me3launcher\bin\Release\net10.0-windows\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\me3 Launcher"; Filename: "{app}\me3launcher.exe"
Name: "{autodesktop}\me3 Launcher"; Filename: "{app}\me3launcher.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\me3launcher.exe"; Description: "{cm:LaunchProgram,me3 Launcher}"; Flags: nowait postinstall skipifsilent
