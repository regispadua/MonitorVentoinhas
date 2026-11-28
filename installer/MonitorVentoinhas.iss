#define MyAppName "Monitor de Ventoinhas"
#define MyAppVersion "1.5.4"
#define MyAppExeName "MonitorVentoinhas.exe"
#define MyAppId "{{04DAB555-BD08-46E0-BAA6-629DE058A9A1}"

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher=Regis
DefaultDirName={autopf}\Monitor de Ventoinhas
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=dist
OutputBaseFilename=MonitorVentoinhas-Setup-{#MyAppVersion}
SetupIconFile=app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
CloseApplications=yes
RestartApplications=no
InfoBeforeFile=antes-de-instalar.txt
VersionInfoVersion={#MyAppVersion}.0
VersionInfoDescription=Instalador do {#MyAppName}
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersion}

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na &Ãrea de Trabalho"; GroupDescription: "Atalhos:"; Flags: checkedonce

[Files]
Source: "..\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LEIA-ME.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\CHANGELOG.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\docs\*"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "update.json.example"; DestDir: "{app}"; DestName: "update.json"; Flags: ignoreversion
Source: "PawnIO_setup.exe"; DestDir: "{tmp}"; Flags: dontcopy

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Comment: "Temperaturas e controle das ventoinhas"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Abrir o {#MyAppName} agora"; Flags: nowait postinstall skipifsilent

[Code]
const
  PawnIOKey = 'SYSTEM\CurrentControlSet\Services\PawnIO';

{ A chave do registro pode sobrar depois de uma desinstalacao, entao o teste real
  e perguntar ao gerenciador de servicos se o driver esta rodando. }
function PawnIOFuncional: Boolean;
var
  Codigo: Integer;
  Arquivo, Imagem: String;
  Conteudo: AnsiString;
begin
  Result := False;
  if not RegQueryStringValue(HKEY_LOCAL_MACHINE, PawnIOKey, 'ImagePath', Imagem) then
    Exit;

  Arquivo := ExpandConstant('{tmp}\sc_pawnio.txt');
  if not Exec(ExpandConstant('{sys}\cmd.exe'),
              '/c sc query PawnIO > "' + Arquivo + '" 2>&1', '',
              SW_HIDE, ewWaitUntilTerminated, Codigo) then
    Exit;

  if not FileExists(Arquivo) then
    Exit;
  if not LoadStringFromFile(Arquivo, Conteudo) then
    Exit;

  Result := Pos('RUNNING', Uppercase(String(Conteudo))) > 0;
end;

procedure InstalarPawnIO;
var
  Codigo: Integer;
begin
  if PawnIOFuncional then
    Exit;

  ExtractTemporaryFile('PawnIO_setup.exe');
  if not Exec(ExpandConstant('{tmp}\PawnIO_setup.exe'), '-install -silent', '',
              SW_HIDE, ewWaitUntilTerminated, Codigo) then
  begin
    MsgBox('NÃ£o foi possÃ­vel executar o instalador do driver PawnIO.' + #13#10 +
           'Sem ele o programa nÃ£o consegue ler as temperaturas nem controlar as ventoinhas.',
           mbError, MB_OK);
    Exit;
  end;

  if Codigo = 3010 then
  begin
    MsgBox('O driver PawnIO foi instalado, mas o Windows pede para reiniciar.' + #13#10 +
           'Reinicie o computador antes de usar o Monitor de Ventoinhas.',
           mbInformation, MB_OK);
    Exit;
  end;

  if not PawnIOFuncional then
    MsgBox('O driver PawnIO nÃ£o ficou ativo (cÃ³digo ' + IntToStr(Codigo) + ').' + #13#10 +
           'O programa foi instalado, mas pode nÃ£o conseguir acessar os sensores.' + #13#10 +
           'Instale o PawnIO manualmente em https://pawnio.eu e abra o programa de novo.',
           mbError, MB_OK);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    InstalarPawnIO;
end;
