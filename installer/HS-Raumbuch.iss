; Inno-Setup-Skript für HS-Raumbuch (Inno Setup 6).
; Wird von build.ps1 aufgerufen, das Version und Quellordner übergibt:
;   ISCC.exe /DAppVersion=1.0.0 /DSourceDir=<Paketordner> /DOutputDir=<dist> HS-Raumbuch.iss
;
; Richtet einen Windows-Dienst ein. Er läuft unter dem eigenen Konto „NT SERVICE\HS-Raumbuch“ und
; darf nur in seinen Datenordner schreiben.

#ifndef AppVersion
  #error AppVersion fehlt – bitte über build.ps1 bauen.
#endif
#ifndef SourceDir
  #error SourceDir fehlt – bitte über build.ps1 bauen.
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif

#define AppName "HS-Raumbuch"
#define AppExe  "HS-Raumbuch.exe"
#define Dienst  "HS-Raumbuch"
#define Adresse "https://localhost:5443/"

[Setup]
; Die AppId darf sich nach der ersten Veröffentlichung nie mehr ändern.
AppId={{FF195BC2-AE2A-401A-B7F6-122D24866363}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=HubeSoft
AppPublisherURL=https://hubesoft.de
AppSupportURL=https://hubesoft.de
AppCopyright=Copyright © 2026 HubeSoft – MIT License
AppComments={cm:AppComment}
VersionInfoVersion={#AppVersion}
VersionInfoCompany=HubeSoft
VersionInfoDescription={#AppName} Setup
VersionInfoProductName={#AppName}
; Dienst und Firewallregel brauchen Administratorrechte
PrivilegesRequired=admin
DefaultDirName={autopf}\HubeSoft\{#AppName}
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
LicenseFile=..\LICENSE.txt
SetupIconFile=..\src\HSRaumbuch.Web\Symbol.ico
WizardStyle=modern
OutputDir={#OutputDir}
OutputBaseFilename={#AppName}_Setup
Compression=lzma2/max
SolidCompression=yes
; Den Dienst hält das Skript selbst an
CloseApplications=no
ShowLanguageDialog=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[CustomMessages]
en.AppComment=Room data for planning and operation, for the whole team in the browser
de.AppComment=Raumdaten für Planung und Betrieb, für das ganze Team im Browser
es.AppComment=Datos de salas para planificación y operación, para todo el equipo en el navegador
fr.AppComment=Données des locaux pour la conception et l’exploitation, pour toute l’équipe dans le navigateur
en.Firewall=Allow access from other computers in the network (Windows Firewall, private and domain networks)
de.Firewall=Zugriff von anderen Rechnern im Netz erlauben (Windows-Firewall, private und Domänennetze)
es.Firewall=Permitir el acceso desde otros equipos de la red (Firewall de Windows, redes privadas y de dominio)
fr.Firewall=Autoriser l’accès depuis d’autres ordinateurs du réseau (pare-feu Windows, réseaux privés et de domaine)
en.Netz=Network:
de.Netz=Netzwerk:
es.Netz=Red:
fr.Netz=Réseau :
en.Oeffnen=Open HS-Raumbuch in the browser
de.Oeffnen=HS-Raumbuch im Browser öffnen
es.Oeffnen=Abrir HS-Raumbuch en el navegador
fr.Oeffnen=Ouvrir HS-Raumbuch dans le navigateur
en.DienstLaeuft=Setting up the service …
de.DienstLaeuft=Dienst wird eingerichtet …
es.DienstLaeuft=Configurando el servicio …
fr.DienstLaeuft=Configuration du service …
en.DienstFehler=The service “HS-Raumbuch” could not be set up or started (step: %1, code %2). Details are in the Windows event log under Application.
de.DienstFehler=Der Dienst „HS-Raumbuch“ konnte nicht eingerichtet oder gestartet werden (Schritt: %1, Code %2). Näheres steht in der Windows-Ereignisanzeige unter Anwendung.
es.DienstFehler=No se pudo configurar o iniciar el servicio «HS-Raumbuch» (paso: %1, código %2). Los detalles están en el Visor de eventos de Windows, en Aplicación.
fr.DienstFehler=Le service « HS-Raumbuch » n’a pas pu être configuré ou démarré (étape : %1, code %2). Les détails figurent dans l’observateur d’événements Windows, sous Application.
en.StoppFehler=The running service “HS-Raumbuch” could not be stopped. Stop it in the Windows services and start Setup again.
de.StoppFehler=Der laufende Dienst „HS-Raumbuch“ ließ sich nicht anhalten. Halte ihn in den Windows-Diensten an und starte das Setup erneut.
es.StoppFehler=No se pudo detener el servicio «HS-Raumbuch». Deténgalo en los servicios de Windows e inicie de nuevo la instalación.
fr.StoppFehler=Le service « HS-Raumbuch » n’a pas pu être arrêté. Arrêtez-le dans les services Windows puis relancez l’installation.
en.DatenBleiben=Your data and backups remain in this folder:%n%n%1%n%nDelete it yourself if you no longer need it.
de.DatenBleiben=Deine Daten und Sicherungen bleiben in diesem Ordner erhalten:%n%n%1%n%nLösche ihn selbst, wenn du ihn nicht mehr brauchst.
es.DatenBleiben=Sus datos y copias de seguridad permanecen en esta carpeta:%n%n%1%n%nElimínela usted mismo si ya no la necesita.
fr.DatenBleiben=Vos données et sauvegardes restent dans ce dossier :%n%n%1%n%nSupprimez-le vous-même si vous n’en avez plus besoin.

[Tasks]
Name: "firewall"; Description: "{cm:Firewall}"; GroupDescription: "{cm:Netz}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[InstallDelete]
; Reste früherer Versionen
Type: filesandordirs; Name: "{app}\wwwroot"
Type: files; Name: "{app}\*.dll"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{#Adresse}"; IconFilename: "{app}\{#AppExe}"; Comment: "{cm:AppComment}"
Name: "{autodesktop}\{#AppName}"; Filename: "{#Adresse}"; IconFilename: "{app}\{#AppExe}"; Comment: "{cm:AppComment}"; Tasks: desktopicon

[Registry]
; Quelle für das Ereignisprotokoll; anlegen darf sie nur ein Administrator.
; Die Meldungsdatei von Windows verwenden, nicht die im Programmordner: Die Ereignisanzeige hält sie
; geöffnet, und dann bliebe sie beim Deinstallieren liegen.
Root: HKLM64; Subkey: "SYSTEM\CurrentControlSet\Services\EventLog\Application\{#AppName}"; ValueType: expandsz; ValueName: "EventMessageFile"; ValueData: "%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\EventLogMessages.dll"; Flags: uninsdeletekey
Root: HKLM64; Subkey: "SYSTEM\CurrentControlSet\Services\EventLog\Application\{#AppName}"; ValueType: dword; ValueName: "TypesSupported"; ValueData: "7"

[Run]
Filename: "{#Adresse}"; Description: "{cm:Oeffnen}"; Flags: nowait postinstall skipifsilent shellexec runasoriginaluser; Check: DienstBereit

[Code]
var
  Bereit: Boolean;

function DienstBereit: Boolean;
begin
  Result := Bereit;
end;

function Aufruf(const Programm, Parameter: String): Integer;
begin
  if not Exec(ExpandConstant('{sys}\') + Programm, Parameter, '', SW_HIDE, ewWaitUntilTerminated, Result) then
    Result := -1;
end;

function DienstVorhanden: Boolean;
begin
  Result := RegKeyExists(HKLM64, 'SYSTEM\CurrentControlSet\Services\{#Dienst}');
end;

{ „net stop“ wartet, bis der Dienst wirklich steht. Code 2 heißt auch: lief gar nicht. }
function Anhalten: Boolean;
var
  Versuch: Integer;
begin
  Result := True;
  if not DienstVorhanden then Exit;
  Aufruf('net.exe', 'stop {#Dienst}');
  for Versuch := 1 to 20 do
  begin
    { findstr liefert 0, wenn „STOPPED“ in der Ausgabe steht; die Zustandsnamen übersetzt sc.exe nicht }
    if Aufruf('cmd.exe', '/c sc.exe query {#Dienst} | findstr.exe /c:STOPPED') = 0 then Exit;
    Sleep(1000);
  end;
  Result := False;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not Anhalten then Result := CustomMessage('StoppFehler');
end;

function Schritt(const Name, Programm, Parameter: String): Boolean;
var
  Code: Integer;
begin
  Code := Aufruf(Programm, Parameter);
  Result := Code = 0;
  Log(Format('%s: %s %s -> %d', [Name, Programm, Parameter, Code]));
  if not Result then
    SuppressibleMsgBox(FmtMessage(CustomMessage('DienstFehler'), [Name, IntToStr(Code)]), mbError, MB_OK, IDOK);
end;

procedure Einrichten;
var
  Daten, Art: String;
begin
  Daten := ExpandConstant('{commonappdata}\HubeSoft\{#AppName}');
  if DienstVorhanden then Art := 'config' else Art := 'create';
  if not Schritt('sc ' + Art, 'sc.exe', Art + ' {#Dienst} binPath= "\"' + ExpandConstant('{app}\{#AppExe}') + '\"" start= auto obj= "NT SERVICE\{#Dienst}" DisplayName= "{#AppName}"') then Exit;
  Aufruf('sc.exe', 'description {#Dienst} "' + CustomMessage('AppComment') + '"');
  Aufruf('sc.exe', 'failure {#Dienst} reset= 86400 actions= restart/60000/restart/60000/restart/300000');

  { Der Ordner enthält Kennwort-Prüfwerte und den Schlüssel des Zertifikats: nur für Dienst und Administratoren.
    Zuerst Besitz und Rechte zurücksetzen, falls jemand den Ordner vorher angelegt hat. }
  ForceDirectories(Daten);
  if not Schritt('icacls 1', 'icacls.exe', '"' + Daten + '" /setowner *S-1-5-32-544 /T /C /Q') then Exit;
  if not Schritt('icacls 2', 'icacls.exe', '"' + Daten + '" /reset /T /C /Q') then Exit;
  if not Schritt('icacls 3', 'icacls.exe', '"' + Daten + '" /inheritance:r /grant:r *S-1-5-18:(OI)(CI)F *S-1-5-32-544:(OI)(CI)F "NT SERVICE\{#Dienst}:(OI)(CI)M" /Q') then Exit;

  { Nur die eigene Regel: Gleichnamige für andere Programmordner, etwa von der Windows-Rückfrage, bleiben }
  Aufruf('netsh.exe', 'advfirewall firewall delete rule name="{#AppName}" program="' + ExpandConstant('{app}\{#AppExe}') + '"');
  if WizardIsTaskSelected('firewall') then
    Schritt('netsh', 'netsh.exe', 'advfirewall firewall add rule name="{#AppName}" dir=in action=allow protocol=TCP profile=domain,private program="' + ExpandConstant('{app}\{#AppExe}') + '"');

  Bereit := Schritt('net start', 'net.exe', 'start {#Dienst}');
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    WizardForm.StatusLabel.Caption := CustomMessage('DienstLaeuft');
    Einrichten;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    Anhalten;
    Aufruf('sc.exe', 'delete {#Dienst}');
    Aufruf('netsh.exe', 'advfirewall firewall delete rule name="{#AppName}" program="' + ExpandConstant('{app}\{#AppExe}') + '"');
  end;
  if (CurUninstallStep = usPostUninstall) and not UninstallSilent then
    MsgBox(FmtMessage(CustomMessage('DatenBleiben'), [ExpandConstant('{commonappdata}\HubeSoft\{#AppName}')]), mbInformation, MB_OK);
end;
