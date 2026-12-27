; Інсталятор для поточного користувача, без прав адміністратора.
#define AppVersion "1.1.0"

[Setup]
AppId={{6B0E5B0C-7C0E-4C0A-9B59-5D2A1F3C8E47}
AppName=Субтитри UA
AppVersion={#AppVersion}
AppVerName=Субтитри UA {#AppVersion}
DefaultDirName={localappdata}\Programs\SubtytryUA
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
; Не дає оновити або видалити файли, поки програма працює.
AppMutex=SubtytryUA.single
SetupIconFile=..\SubtytryUA-source\app.ico
UninstallDisplayIcon={app}\SubtytryUA.exe
OutputDir=..\..\dist
OutputBaseFilename=SubtytryUA-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "uk"; MessagesFile: "compiler:Languages\Ukrainian.isl"

[Files]
Source: "..\..\build\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Субтитри UA"; Filename: "{app}\SubtytryUA.exe"
Name: "{autodesktop}\Субтитри UA"; Filename: "{app}\SubtytryUA.exe"

[Run]
Filename: "{app}\SubtytryUA.exe"; Description: "{cm:LaunchProgram,Субтитри UA}"; Flags: nowait postinstall skipifsilent

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Data: String;
begin
  if CurUninstallStep <> usPostUninstall then Exit;
  Data := ExpandConstant('{localappdata}\SubtytryUA');
  if DirExists(Data) and (SuppressibleMsgBox(
      'Видалити також завантажені моделі (близько 800 МБ) і налаштування?' + #13#10 +
      'Якщо залишити, після повторного встановлення їх не доведеться завантажувати знову.',
      mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
    DelTree(Data, True, True, True);
end;
