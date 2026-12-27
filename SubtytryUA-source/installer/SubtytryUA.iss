; Інсталятор для поточного користувача, без прав адміністратора.
#define AppVersion "1.3.1"

[Setup]
AppId={{6B0E5B0C-7C0E-4C0A-9B59-5D2A1F3C8E47}
AppName=SubGlobe
AppVersion={#AppVersion}
AppVerName=SubGlobe {#AppVersion}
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
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "cs"; MessagesFile: "compiler:Languages\Czech.isl"
Name: "uk"; MessagesFile: "compiler:Languages\Ukrainian.isl"

[CustomMessages]
uk.DeleteData=Видалити також завантажені моделі (близько 800 МБ) і налаштування?%n%nЯкщо залишити, після повторного встановлення їх не доведеться завантажувати знову.
en.DeleteData=Also delete the downloaded models (about 800 MB) and settings?%n%nIf you keep them, they will not need to be downloaded again after reinstalling.
cs.DeleteData=Odstranit také stažené modely (asi 800 MB) a nastavení?%n%nPokud je ponecháte, po opětovné instalaci je nebude nutné znovu stahovat.

[Files]
Source: "..\..\build\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
; Ярлики з колишньою назвою програми.
Type: files; Name: "{autoprograms}\Субтитри UA.lnk"
Type: files; Name: "{autodesktop}\Субтитри UA.lnk"
Type: files; Name: "{autoprograms}\Subtytry UA.lnk"
Type: files; Name: "{autodesktop}\Subtytry UA.lnk"

[Icons]
Name: "{autoprograms}\SubGlobe"; Filename: "{app}\SubtytryUA.exe"
Name: "{autodesktop}\SubGlobe"; Filename: "{app}\SubtytryUA.exe"

[Run]
Filename: "{app}\SubtytryUA.exe"; Description: "{cm:LaunchProgram,SubGlobe}"; Flags: nowait postinstall skipifsilent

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
