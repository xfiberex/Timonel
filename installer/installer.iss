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

; El runtime que se descarga si falta. Va con su versión y su SHA-256, los del catálogo de winget, porque se ejecuta como
; administrador: una dirección que siempre dé el último no se podría comprobar. Windows Update lo pone al día después.
;   winget show Microsoft.DotNet.Runtime.11 --exact
#define DotNetMajor "11"
#define DotNetUrl "https://download.microsoft.com/download/a76216d3-664c-4cde-9d9f-89ab47f222fd/94b45785-2d0b-457d-96c0-5b719e1b6efb/dotnet-runtime-11.0.1-win-x64.exe"
#define DotNetHash "5f007d8943c9d330fb229468a91e89aae7e56842772056fd01d306e8d52e60e6"

[Setup]
#ifdef Test
AppId={{6F0B1B52-6B0C-4E0E-9C55-6E1D2C7A9F10}
AppName={#Name} (prueba)
PrivilegesRequired=lowest
#else
; No cambiarlo nunca: es lo que hace que una versión actualice a la anterior.
AppId={{2C9E7A64-58D1-4B7F-8E3A-91F4D0B6C573}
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
es.DotNetTitle=Falta .NET {#DotNetMajor}
en.DotNetTitle=.NET {#DotNetMajor} is missing
es.DotNetText=Timonel lo necesita. Se descarga de Microsoft y se instala.
en.DotNetText=Timonel needs it. It is being downloaded from Microsoft and installed.
es.DotNetFailed=No se pudo instalar .NET {#DotNetMajor}, y Timonel no funciona sin él:%n%1%n%nInstálalo a mano desde https://dotnet.microsoft.com y vuelve a intentarlo.
en.DotNetFailed=.NET {#DotNetMajor} couldn’t be installed, and Timonel doesn’t work without it:%n%1%n%nInstall it yourself from https://dotnet.microsoft.com and try again.
es.StillOpen=Timonel está abierto. Ciérralo; si está junto al reloj, con clic derecho y Salir.
en.StillOpen=Timonel is open. Close it; if it’s next to the clock, right-click it and choose Exit.
es.DeleteData=¿Borrar también tus ajustes y tus historiales de Timonel?%n%nEstán en:%n%1
en.DeleteData=Delete your Timonel settings and history too?%n%nThey are in:%n%1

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
  NeedsRestartCode = 3010;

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

// Mira lo mismo que mira .NET al abrir la app: la carpeta de los runtimes compartidos.
function HasDotNet: Boolean;
var
  Found: TFindRec;
begin
  Result := FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.NETCore.App\{#DotNetMajor}.*'), Found);
  if Result then FindClose(Found);
end;

function InstallDotNet: String;
var
  Page: TDownloadWizardPage;
  Code: Integer;
begin
  Result := '';
  Page := CreateDownloadPage(CustomMessage('DotNetTitle'), CustomMessage('DotNetText'), nil);
  Page.Clear;
  Page.Add('{#DotNetUrl}', 'dotnet-runtime.exe', '{#DotNetHash}');
  if not WizardSilent then Page.Show;
  try
    try
      Page.Download;
      if not Exec(ExpandConstant('{tmp}\dotnet-runtime.exe'), '/install /quiet /norestart', '', SW_HIDE, ewWaitUntilTerminated, Code) then
        Result := SysErrorMessage(Code)
      else if (Code <> 0) and (Code <> NeedsRestartCode) then
        Result := SysErrorMessage(Code);
    except
      Result := GetExceptionMessage;
    end;
  finally
    if not WizardSilent then Page.Hide;
  end;
  if Result <> '' then Result := FmtMessage(CustomMessage('DotNetFailed'), [Result]);
end;

// Antes de vaciar nada. La carpeta no se puede elegir en la ventana, pero sí con /DIR= en la línea de comandos.
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Folder: String;
begin
  Result := '';
  Folder := ExpandConstant('{app}');
  if DirExists(Folder) and HasEntries(Folder) and not FileExists(AddBackslash(Folder) + '{#Exe}') then
    Result := FmtMessage(CustomMessage('ForeignFolder'), [Folder])
  else if not HasDotNet then
    Result := InstallDotNet;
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
