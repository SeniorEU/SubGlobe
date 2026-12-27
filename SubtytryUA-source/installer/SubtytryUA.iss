; Інсталятор для поточного користувача, без прав адміністратора.
#define AppVersion "1.2.0"

[Setup]
AppId={{6B0E5B0C-7C0E-4C0A-9B59-5D2A1F3C8E47}
AppName={cm:AppTitle}
AppVersion={#AppVersion}
AppVerName={cm:AppTitle} {#AppVersion}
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
ShowLanguageDialog=auto

[Languages]
Name: "uk"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "cs"; MessagesFile: "compiler:Languages\Czech.isl"

[CustomMessages]
uk.AppTitle=Субтитри UA
en.AppTitle=Subtytry UA
cs.AppTitle=Subtytry UA
uk.DeleteData=Видалити також завантажені моделі (близько 800 МБ) і налаштування?%n%nЯкщо залишити, після повторного встановлення їх не доведеться завантажувати знову.
en.DeleteData=Also delete the downloaded models (about 800 MB) and settings?%n%nIf you keep them, they will not need to be downloaded again after reinstalling.
cs.DeleteData=Odstranit také stažené modely (asi 800 MB) a nastavení?%n%nPokud je ponecháte, po opětovné instalaci je nebude nutné znovu stahovat.

[Files]
Source: "..\..\build\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{cm:AppTitle}"; Filename: "{app}\SubtytryUA.exe"
Name: "{autodesktop}\{cm:AppTitle}"; Filename: "{app}\SubtytryUA.exe"

[Run]
Filename: "{app}\SubtytryUA.exe"; Description: "{cm:LaunchProgram,{cm:AppTitle}}"; Flags: nowait postinstall skipifsilent

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Data: String;
begin
  if CurUninstallStep <> usPostUninstall then Exit;
  Data := ExpandConstant('{localappdata}\SubtytryUA');
  if DirExists(Data) and (SuppressibleMsgBox(
      CustomMessage('DeleteData'),
      mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
    DelTree(Data, True, True, True);
end;
