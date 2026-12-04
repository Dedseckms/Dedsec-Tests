#ifndef Architecture
 #define Architecture "x64"
#endif
#ifndef PayloadDir
 #define PayloadDir "..\artifacts\legacy\x64"
#endif
#ifndef Net48Installer
 #define Net48Installer "..\.tools\legacy\ndp48-offline.exe"
#endif
[Setup]
AppId={{41C2DDEB-7409-445F-A91E-415F0901BDF2}
AppName=Dedsec Tests Legacy
AppVersion=0.1.0
AppPublisher=Dedseckms
DefaultDirName={localappdata}\Programs\DedsecTests.Legacy
DefaultGroupName=Dedsec Tests Legacy
PrivilegesRequired=lowest
MinVersion=6.1sp1
OutputBaseFilename=DedsecTests-Legacy-0.1.0-Setup-{#Architecture}
SetupIconFile=..\src\Dedsec.Tests\Assets\app.ico
UninstallDisplayIcon={app}\Dedsec.Tests.Legacy.exe
LicenseFile=..\LICENSE-RU.txt
WizardStyle=modern dark
WizardImageFile=..\installer\wizard.bmp
WizardSmallImageFile=..\installer\small.bmp
Compression=lzma2/fast
SolidCompression=yes
#if Architecture == "x64"
ArchitecturesAllowed=x64compatible
#endif
[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion
Source: "{#Net48Installer}"; Flags: dontcopy
[Icons]
Name: "{group}\Dedsec Tests Legacy"; Filename: "{app}\Dedsec.Tests.Legacy.exe"
Name: "{autodesktop}\Dedsec Tests Legacy"; Filename: "{app}\Dedsec.Tests.Legacy.exe"; Tasks: desktop
[Tasks]
Name: desktop; Description: "Ярлык на рабочем столе"; Flags: unchecked
[Run]
Filename: "{app}\Dedsec.Tests.Legacy.exe"; Description: "Запустить Legacy Preview"; Flags: postinstall nowait skipifsilent; Check: HasNet48
[Code]
function HasNet48: Boolean;
var Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 528040);
end;
function PrepareToInstall(var NeedsRestart: Boolean): String;
var Code: Integer;
begin
  Result := '';
  if HasNet48 then exit;
  if MsgBox('Legacy требует Microsoft .NET Framework 4.8. Официальный офлайн-компонент входит в Setup. Разрешить его установку с отдельным запросом прав Windows? Действуют условия Microsoft .NET Framework. Возможна перезагрузка.', mbConfirmation, MB_YESNO) <> IDYES then begin
    Result := 'Установи .NET Framework 4.8, чтобы запустить Legacy. Основной Dedsec Tests здесь не заменяется.';
    exit;
  end;
  ExtractTemporaryFile('ndp48-offline.exe');
  if not ShellExec('runas', ExpandConstant('{tmp}\ndp48-offline.exe'), '/passive /norestart', '', SW_SHOW, ewWaitUntilTerminated, Code) then begin
    Result := 'Установка .NET не запущена. Проверь разрешение UAC и обновления Windows 7 SP1.'; exit;
  end;
  if (Code = 3010) or (Code = 1641) then NeedsRestart := True;
  if not HasNet48 then Result := 'Microsoft .NET Framework 4.8 ещё не обнаружен. Перезагрузи компьютер после его установки или проверь журнал официального установщика.';
end;
