; Inno Setup Script for XMRiGUI
; To build the installer:
; 1. Run dotnet publish XMRiGUI.csproj -c Release -o Releases/publish
; 2. Open this file in Inno Setup and click 'Compile'

[Setup]
AppId={{D3F7B29E-8A5E-4B9B-B8A1-D9F5E67C9242}}
AppName=XMRiGUI
AppVersion=2.0.0
AppPublisher=Freetime Maker
AppPublisherURL=https://github.com/FreetimeMaker/XMRiGUI-Windows
AppSupportURL=https://github.com/FreetimeMaker/XMRiGUI-Windows/issues
AppUpdatesURL=https://github.com/FreetimeMaker/XMRiGUI-Windows/releases
DefaultDirName={autopf}\XMRiGUI
DefaultGroupName=XMRiGUI
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
AllowNoIcons=yes
; The following line specifies the icon for the installer itself
SetupIconFile=.\xmrigui.ico
; Since there is no certificate, we inform the user
OutputBaseFilename=XMRiGUI_Setup
Compression=lzma
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"


[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "Releases\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\XMRiGUI"; Filename: "{app}\XMRiGUI.exe"; IconFilename: "{app}\xmrigui.ico"
Name: "{group}\{cm:UninstallProgram,XMRiGUI}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\XMRiGUI"; Filename: "{app}\XMRiGUI.exe"; Tasks: desktopicon; IconFilename: "{app}\xmrigui.ico"

[Run]
Filename: "{app}\XMRiGUI.exe"; Description: "{cm:LaunchProgram,XMRiGUI}"; Flags: nowait postinstall skipifsilent

[Code]
procedure InitializeWizard;
begin
  MsgBox('Important Security Note: This software is NOT digitally signed.' + #13#10#13#10 +
         'Windows SmartScreen may show a warning during installation. ' +
         'This is expected for open-source mining software. ' +
         'Please click "More Info" and then "Run Anyway" if prompted.', mbInformation, MB_OK);
end;
