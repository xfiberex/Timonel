; Instalador de Timonel, para Inno Setup 6. Se compila con installer\build.ps1, que pasa por /D:
;
;   Version      la de Directory.Build.props
;   PublishDir   lo que dejó dotnet publish, con las licencias
;   Test         (opcional) la variante de installer\test.ps1: sin permisos, con otra identidad y sin accesos directos

#ifndef Version
  #error Falta /DVersion. Compila con installer\build.ps1.
#endif
#ifndef PublishDir
  #error Falta /DPublishDir. Compila con installer\build.ps1.
#endif

#define Name "Timonel"
#define Exe "Timonel.exe"
#define Url "https://github.com/xfiberex/Timonel"

; La identidad con la que Windows lo apunta. No cambiarla nunca: es lo que hace que una versión actualice a la anterior.
#ifdef Test
  #define Id "{6F0B1B52-6B0C-4E0E-9C55-6E1D2C7A9F10}"
#else
  #define Id "{2C9E7A64-58D1-4B7F-8E3A-91F4D0B6C573}"
#endif

[Setup]
AppId={{#Id}
#ifdef Test
AppName={#Name} (prueba)
PrivilegesRequired=lowest
#else
AppName={#Name}
; Program Files no es solo costumbre: Timonel se vuelve a abrir a sí mismo como administrador, y en una carpeta del usuario
; cualquier programa podría cambiarle el ejecutable antes.
PrivilegesRequired=admin
#endif
AppVersion={#Version}
AppVerName={#Name} {#Version}
VersionInfoVersion={#Version}
AppPublisher=xfiberex
AppPublisherURL={#Url}
AppSupportURL={#Url}/issues
AppUpdatesURL={#Url}/releases
DefaultDirName={autopf}\{#Name}
; Sin elegir carpeta: la instalación vacía la suya antes de copiar. Ver PrepareToInstall.
DisableDirPage=yes
DisableProgramGroupPage=yes
OutputBaseFilename={#Name}-Setup-{#Version}
SetupIconFile=..\src\Timonel\Assets\app.ico
UninstallDisplayIcon={app}\{#Exe}
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
; Pide a Timonel que se cierre, también si está en la bandeja. Sin «force»: con una instalación en marcha se niega, y entonces
; decide el usuario.
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"; LicenseFile: "license.es.txt"
Name: "en"; MessagesFile: "compiler:Default.isl"; LicenseFile: "license.en.txt"

[CustomMessages]
es.ForeignFolder=La carpeta de destino ya existe y no es de Timonel:%n%1%n%nEl instalador la vaciaría antes de copiar, así que no sigue.
en.ForeignFolder=The destination folder already exists and isn’t Timonel’s:%n%1%n%nSetup would empty it before copying, so it won’t continue.
es.StillOpen=Timonel está abierto. Ciérralo; si está junto al reloj, con clic derecho y Salir.
en.StillOpen=Timonel is open. Close it; if it’s next to the clock, right-click it and choose Exit.
es.DeleteData=¿Borrar también tus ajustes, tus historiales y los cambios de servicios que podías deshacer desde Timonel?%n%nEstán en:%n%1
en.DeleteData=Delete your settings, your history, and the service changes you could undo from Timonel?%n%nThey are in:%n%1

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[InstallDelete]
; Lo que una versión nueva ya no trae no puede quedarse mezclado con ella.
Type: filesandordirs; Name: "{app}\*"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[UninstallDelete]
; Tras una actualización, Inno ya no sabe que esta carpeta la creó él.
Type: dirifempty; Name: "{app}"

#ifndef Test
[Icons]
Name: "{autoprograms}\{#Name}"; Filename: "{app}\{#Exe}"
Name: "{autodesktop}\{#Name}"; Filename: "{app}\{#Exe}"; Tasks: desktopicon

#endif

[Run]
; Timonel se ha actualizado a sí mismo, y vuelve a abrirse.
Filename: "{app}\{#Exe}"; Flags: nowait runasoriginaluser; Check: IsSelfUpdate
#ifndef Test
; Como el usuario y no con los permisos del instalador: Timonel los pide cuando le hacen falta.
Filename: "{app}\{#Exe}"; Description: "{cm:LaunchProgram,{#Name}}"; Flags: nowait postinstall skipifsilent runasoriginaluser
#endif

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  MarksKey = 'Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run';
  SetupKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#Id}_is1';

// Lo pasa Timonel cuando abre el instalador de su versión nueva.
function IsSelfUpdate: Boolean;
begin
  Result := ExpandConstant('{param:update|0}') = '1';
end;

function HasEntries(const Folder: String): Boolean;
var
  Found: TFindRec;
begin
  Result := False;
  if not FindFirst(AddBackslash(Folder) + '*', Found) then Exit;
  try
    repeat
      Result := (Found.Name <> '.') and (Found.Name <> '..');
    until Result or not FindNext(Found);
  finally
    FindClose(Found);
  end;
end;

// La carpeta en la que Windows tiene apuntado Timonel. Si una actualización se cortó, puede no quedar ni el ejecutable.
function IsRegistered(const Folder: String): Boolean;
var
  Known: String;
begin
  Result := RegQueryStringValue(HKA, SetupKey, 'InstallLocation', Known)
    and (CompareText(RemoveBackslashUnlessRoot(Known), RemoveBackslashUnlessRoot(Folder)) = 0);
end;

// Antes de vaciar nada. La carpeta no se puede elegir en la ventana, pero sí con /DIR= en la línea de comandos.
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Folder: String;
begin
  Result := '';
  Folder := ExpandConstant('{app}');
  if DirExists(Folder) and HasEntries(Folder) and not FileExists(AddBackslash(Folder) + '{#Exe}') and not IsRegistered(Folder) then
    Result := FmtMessage(CustomMessage('ForeignFolder'), [Folder]);
end;

// El desinstalador no sabe pedirle a un programa que se cierre.
function InitializeUninstall: Boolean;
begin
  Result := True;
  while Result and CheckForMutexes('Local\Timonel') do
    Result := not UninstallSilent and (MsgBox(CustomMessage('StillOpen'), mbError, MB_RETRYCANCEL) = IDRETRY);
end;

// Lo que Timonel dejó fuera de su carpeta. La entrada de arranque, solo si es la de esta copia.
procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Command, Data: String;
begin
  if Step <> usPostUninstall then Exit;

  if RegQueryStringValue(HKCU, RunKey, '{#Name}', Command)
    and (Pos(Lowercase(AddBackslash(ExpandConstant('{app}'))), Lowercase(Command)) > 0) then
  begin
    RegDeleteValue(HKCU, RunKey, '{#Name}');
    RegDeleteValue(HKCU, MarksKey, '{#Name}');
  end;

  Data := ExpandConstant('{localappdata}\{#Name}');
  if not UninstallSilent and DirExists(Data)
    and (MsgBox(FmtMessage(CustomMessage('DeleteData'), [Data]), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES) then
    DelTree(Data, True, True, True);
end;
