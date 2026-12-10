; YA-ROT - installatore Windows (Inno Setup 6), ripreso da YA-NEC: cartella C:\YA-ROT modificabile (niente Programmi, niente AppData: impostazioni e modelli restano in
; C:\YA-ROT\Dati come con lo zip, cosi' l'aggiornamento automatico continua a funzionare), collegamenti nel menu Start e sul desktop.
; Compilato da .github/workflows/build.yml: iscc /DVer=1.0.5 /DArch=x64 /DSrc=<cartella dello zip> /DOut=<uscita> ya-rot.iss
#ifndef YVer
  #define YVer "0.0.0"
#endif
#ifndef YArch
  #define YArch "x64"
#endif
#ifndef YNome
  #define YNome "windows-" + YArch
#endif

[Setup]
AppId={{7D2815A9-4ABE-468F-BC7C-641502C62500}
AppName=YA-ROT
CloseApplications=force
AppVersion={#YVer}
AppVerName=YA-ROT {#YVer}
AppPublisher=Costantino Cerrotta IC8TEM
AppPublisherURL=https://github.com/ic8tem/YA-ROT
AppSupportURL=https://github.com/ic8tem/YA-ROT/wiki
AppUpdatesURL=https://github.com/ic8tem/YA-ROT/releases
DefaultDirName={sd}\YA-ROT
DefaultGroupName=YA-ROT
DisableProgramGroupPage=yes
LicenseFile={#YSrc}\LICENSE
SetupIconFile={#YIcona}
UninstallDisplayIcon={app}\YA-ROT.exe
OutputDir={#YOut}
OutputBaseFilename=YA-ROT-{#YVer}-{#YNome}-setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; niente diritti di amministratore: la cartella resta dell'utente e scrivibile
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
UsePreviousAppDir=yes
#if YArch == "x64"
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#elif YArch == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#endif
#ifdef YWin7
MinVersion=6.1sp1
#else
MinVersion=10.0
#endif

[Languages]
Name: "it"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktop"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; i file di lavoro dell'utente (Dati\config.ini, modelli salvati, registri) non vengono toccati: si installano solo i file del pacchetto
Source: "{#YSrc}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\YA-ROT"; Filename: "{app}\YA-ROT.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\YA-ROT"; Filename: "{app}\YA-ROT.exe"; WorkingDir: "{app}"; Tasks: desktop

[Run]
Filename: "{app}\YA-ROT.exe"; Description: "{cm:LaunchProgram,YA-ROT}"; Flags: nowait postinstall skipifsilent
; aggiornamento automatico (setup silenzioso lanciato da YA-ROT): a fine installazione si riapre il programma
; dalla 0.7.0 YA-ROT passa /NORELAUNCH e si riapre con il suo script, dopo essersi chiuso del tutto
Filename: "{app}\YA-ROT.exe"; Flags: nowait; Check: RiapriDopoAggiornamento

[UninstallDelete]
; si tolgono solo i file temporanei; impostazioni e modelli dell'utente in Dati\ restano (l'utente li cancella se vuole)
Type: filesandordirs; Name: "{app}\Dati\tmp"

[Code]
function RiapriDopoAggiornamento: Boolean;
var i: Integer;
begin
  Result := WizardSilent;
  for i := 1 to ParamCount do
    if CompareText(ParamStr(i), '/NORELAUNCH') = 0 then Result := False;
end;
