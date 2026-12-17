; Instalador de MU MOBA (ONLINE).
; Se compila con tools\build-installer.ps1, que pasa las rutas y la IP por /D.
;   Instala el cliente y las DLL de Visual C++ que necesita, y ofrece abrir el juego.

#ifndef ClientDir
  #error Falta /DClientDir
#endif
#ifndef ConfigFile
  #error Falta /DConfigFile
#endif
#ifndef StateFile
  #error Falta /DStateFile
#endif
#ifndef CrtDir
  #error Falta /DCrtDir
#endif
#ifndef OutDir
  #define OutDir "."
#endif
#ifndef ServerIP
  #define ServerIP "juego.mumobax.com"
#endif
#ifndef PortalUrl
  #define PortalUrl "https://mumobax.com"
#endif
#ifndef AppVersion
  #define AppVersion "1.0"
#endif

; Lo que abren los accesos directos: el actualizador (muestra su ventana y lanza Main.exe al terminar).
#define Launcher "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File """"{app}\Actualizar.ps1"""""

[Setup]
AppId={{6D3F8B1E-4C52-4B7A-9E0A-EC11B5E5A2A1}
AppName=MU MOBA
AppVersion={#AppVersion}
AppPublisher=MU MOBA (servidor privado de MU Online hecho por fans)
DefaultDirName={autopf}\MU MOBA
DefaultGroupName=MU MOBA
DisableProgramGroupPage=yes
OutputDir={#OutDir}
OutputBaseFilename=MuMoba-Setup
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64compatible
ArchitecturesAllowed=x64compatible
Compression=lzma2/normal
SolidCompression=no
WizardStyle=modern
UninstallDisplayIcon={app}\Main.exe
DiskSpanning=no
CloseApplications=no

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"

[Dirs]
; el juego escribe config.ini y registros en su carpeta
Name: "{app}"; Permissions: users-modify

[Files]
Source: "{#ClientDir}\*"; DestDir: "{app}"; Excludes: "MuError.log,MuClient.lib,config.ini,config.ini.template,*.dmp,*.pdb,bench_*.txt"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#ConfigFile}"; DestDir: "{app}"; DestName: "config.ini"; Flags: ignoreversion
; lo que queda instalado, para que el actualizador solo baje lo que cambie en las versiones siguientes
Source: "{#StateFile}"; DestDir: "{app}\actualizador"; DestName: "instalado.json"; Flags: ignoreversion
Source: "{#CrtDir}\vcruntime140.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#CrtDir}\vcruntime140_1.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#CrtDir}\msvcp140.dll"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
; el acceso directo abre el actualizador, que baja lo nuevo (si hay) y despues lanza Main.exe
Name: "{group}\MU MOBA"; Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "{#Launcher}"; IconFilename: "{app}\Main.exe"; WorkingDir: "{app}"
Name: "{group}\Desinstalar MU MOBA"; Filename: "{uninstallexe}"
Name: "{autodesktop}\MU MOBA"; Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "{#Launcher}"; IconFilename: "{app}\Main.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "{#Launcher}"; WorkingDir: "{app}"; Description: "Abrir MU MOBA ahora"; Flags: nowait postinstall skipifsilent runasoriginaluser

[UninstallDelete]
; los archivos que baja el actualizador no estan en el registro del instalador
Type: filesandordirs; Name: "{app}"

[Code]
procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpFinished then
  begin
    WizardForm.FinishedLabel.Caption := 'MU MOBA quedo instalado.' + #13#10 + #13#10 +
      'Pasos para jugar:' + #13#10 +
      '  1. Crea tu cuenta en {#PortalUrl}' + #13#10 +
      '  2. Abre MU MOBA desde el acceso directo (el lanzador actualiza el juego solo).' + #13#10 + #13#10 +
      'Si no conecta, puede que el servidor este apagado.';
    WizardForm.FinishedLabel.AutoSize := True;
  end;
end;
