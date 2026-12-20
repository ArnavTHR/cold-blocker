#define MyAppName "ColdBlocker"
#define MyAppVersion "0.9.0"
#define MyAppExeName "ColdBlocker.exe"

; ============================================
; ColdBlocker Windows Installer
; ============================================

[Setup]

AppId=ColdBlocker.Desktop
AppName={#MyAppName}
AppVersion={#MyAppVersion}

DefaultDirName={localappdata}\Programs\ColdBlocker

DefaultGroupName=ColdBlocker

PrivilegesRequired=lowest

ArchitecturesAllowed=x64compatible

OutputDir=Output
OutputBaseFilename=ColdBlocker-Setup

SetupIconFile=..\Assets\ColdBlocker.ico

UninstallDisplayIcon={app}\ColdBlocker.exe
UninstallDisplayName=ColdBlocker

Compression=lzma2
SolidCompression=yes

WizardStyle=modern

DisableProgramGroupPage=yes
DisableWelcomePage=no

CloseApplications=yes
RestartApplications=no

VersionInfoVersion=0.9.0.0
VersionInfoProductName=ColdBlocker
VersionInfoDescription=ColdBlocker Setup

; ============================================
; Installation language
; ============================================

[Languages]

Name: "english"; MessagesFile: "compiler:Default.isl"

; ============================================
; Optional installation preferences
; ============================================

[Tasks]

Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"

Name: "startup"; Description: "Launch ColdBlocker when I sign in to Windows"; GroupDescription: "Startup preferences:"; Flags: unchecked

Name: "chromebridge"; Description: "Connect my existing ColdBlocker Chrome extension"; GroupDescription: "Browser integration:"

; ============================================
; Application files
; ============================================

[Files]

; Desktop application

Source: "..\publish\Desktop\ColdBlocker.exe"; DestDir: "{app}"; Flags: ignoreversion

; Native messaging bridge

Source: "..\publish\Bridge\ColdBlocker.Bridge.exe"; DestDir: "{app}\Bridge"; Flags: ignoreversion

; Chrome communication manifest

Source: "Generated\host.json"; DestDir: "{app}\Bridge"; Flags: ignoreversion

; Browser extension files

Source: "..\BrowserExtension\manifest.json"; DestDir: "{app}\BrowserExtension"; Flags: ignoreversion

Source: "..\BrowserExtension\background.js"; DestDir: "{app}\BrowserExtension"; Flags: ignoreversion

Source: "..\BrowserExtension\blocked.html"; DestDir: "{app}\BrowserExtension"; Flags: ignoreversion

Source: "..\BrowserExtension\blocked.css"; DestDir: "{app}\BrowserExtension"; Flags: ignoreversion

Source: "..\BrowserExtension\icons\*.png"; DestDir: "{app}\BrowserExtension\icons"; Flags: ignoreversion

; Branding

Source: "..\Assets\ColdBlocker.ico"; DestDir: "{app}\Assets"; Flags: ignoreversion

Source: "..\Assets\ColdBlocker.png"; DestDir: "{app}\Assets"; Flags: ignoreversion

; ============================================
; Application shortcuts
; ============================================

[Icons]

; Start menu

Name: "{userprograms}\ColdBlocker"; Filename: "{app}\ColdBlocker.exe"; WorkingDir: "{app}"

; Desktop

Name: "{userdesktop}\ColdBlocker"; Filename: "{app}\ColdBlocker.exe"; WorkingDir: "{app}"; Tasks: desktopicon

; Optional Windows startup

Name: "{userstartup}\ColdBlocker"; Filename: "{app}\ColdBlocker.exe"; WorkingDir: "{app}"; Tasks: startup

; ============================================
; Chrome native messaging registration
; ============================================

[Registry]

Root: HKCU; Subkey: "Software\Google\Chrome\NativeMessagingHosts\com.coldblocker.bridge"; ValueType: string; ValueName: ""; ValueData: "{app}\Bridge\host.json"; Tasks: chromebridge

; ============================================
; Launch after installation
; ============================================

[Run]

Filename: "{app}\ColdBlocker.exe"; Description: "Launch ColdBlocker"; Flags: nowait postinstall skipifsilent

; ============================================
; Preserve previous bridge registration
; ============================================

[Code]

const
  BridgeKey = 'Software\Google\Chrome\NativeMessagingHosts\com.coldblocker.bridge';

  BackupKey = 'Software\ColdBlocker\Installer';


procedure CurStepChanged(CurStep: TSetupStep);
var
  OldManifest: String;
  NewManifest: String;
begin

  if CurStep = ssInstall then
  begin

    if WizardIsTaskSelected('chromebridge') then
    begin

      NewManifest := ExpandConstant('{app}\Bridge\host.json');

      if RegQueryStringValue(
        HKCU,
        BridgeKey,
        '',
        OldManifest
      ) then
      begin

        if CompareText(OldManifest, NewManifest) <> 0 then
        begin

          if not RegWriteStringValue(
            HKCU,
            BackupKey,
            'PreviousManifest',
            OldManifest
          ) then
          begin
            RaiseException(
              'Unable to preserve the existing browser registration.'
            );
          end;

        end;

      end;

    end;

  end;

end;


procedure CurUninstallStepChanged(
  CurUninstallStep: TUninstallStep
);
var
  CurrentManifest: String;
  PreviousManifest: String;
  InstalledManifest: String;
begin

  if CurUninstallStep = usUninstall then
  begin

    InstalledManifest :=
      ExpandConstant('{app}\Bridge\host.json');

    if RegQueryStringValue(
      HKCU,
      BridgeKey,
      '',
      CurrentManifest
    ) then
    begin

      if CompareText(
        CurrentManifest,
        InstalledManifest
      ) = 0 then
      begin

        if RegQueryStringValue(
          HKCU,
          BackupKey,
          'PreviousManifest',
          PreviousManifest
        ) and FileExists(PreviousManifest) then
        begin

          RegWriteStringValue(
            HKCU,
            BridgeKey,
            '',
            PreviousManifest
          );

        end
        else
        begin

          RegDeleteValue(
            HKCU,
            BridgeKey,
            ''
          );

          RegDeleteKeyIfEmpty(
            HKCU,
            BridgeKey
          );

        end;

      end;

    end;

    RegDeleteValue(
      HKCU,
      BackupKey,
      'PreviousManifest'
    );

    RegDeleteKeyIfEmpty(
      HKCU,
      BackupKey
    );

  end;

end;