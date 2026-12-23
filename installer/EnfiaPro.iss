; Inno Setup 6.5+ (https://jrsoftware.org/isinfo.php)
; Ο installer είναι ΕΞ ΟΛΟΚΛΗΡΟΥ στα ελληνικά (Greek.isl δίπλα σε αυτό το αρχείο).
; Εγκαθιστά την εφαρμογή και ΚΑΤΕΒΑΖΕΙ/ΕΓΚΑΘΙΣΤΑ αυτόματα το Microsoft .NET 11 Desktop Runtime όταν:
;   • δεν υπάρχει καμία έκδοση 11.x στο σύστημα, ή
;   • υπάρχει νεότερη έκδοση 11.x από την εγκατεστημένη (ενημέρωση).
; Αν δεν υπάρχει σύνδεση στο διαδίκτυο και το .NET 11 υπάρχει ήδη, η εγκατάσταση συνεχίζεται κανονικά.
#define AppName "ΕΝΦΙΑ Pro"
#define AppExe "EnfiaPro.exe"
#ifndef AppVersion
  #define AppVersion "3.3.0"
#endif
; Η εφαρμογή απαιτεί ΑΠΟΚΛΕΙΣΤΙΚΑ .NET 11 (net11.0-windows).
#define RuntimeMajor "11"
#define RuntimeUrl "https://aka.ms/dotnet/" + RuntimeMajor + ".0/windowsdesktop-runtime-win-x64.exe"
#define LatestUrl "https://builds.dotnet.microsoft.com/dotnet/WindowsDesktop/" + RuntimeMajor + ".0/latest.version"

[Setup]
#ifdef IsolatedTest
; Μόνο για τη δοκιμή αποτυχίας εγκατάστασης: άλλη ταυτότητα, χωρίς δικαιώματα διαχειριστή. Δεν διανέμεται ποτέ.
AppId={{B6E2C1D4-5A7F-4C3E-9D21-7E4A8F0C1B35}-isolated-test
#else
AppId={{B6E2C1D4-5A7F-4C3E-9D21-7E4A8F0C1B35}
#endif
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=ΕΝΦΙΑ Pro
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\EnfiaPro
DefaultGroupName={#AppName}
OutputBaseFilename=EnfiaPro-Setup-{#AppVersion}
OutputDir=output
Compression=lzma2
SolidCompression=yes
#ifdef IsolatedTest
PrivilegesRequired=lowest
#else
PrivilegesRequired=admin
#endif
CloseApplications=yes
RestartApplications=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\Assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
WizardStyle=modern dynamic
LicenseFile=..\Data\docs\license.txt
ShowLanguageDialog=no
LanguageDetectionMethod=none

[Languages]
Name: "greek"; MessagesFile: "Greek.isl"

[Tasks]
Name: "desktopicon"; Description: "Δημιουργία συντόμευσης στην &επιφάνεια εργασίας"; Flags: unchecked

[Files]
Source: "rollback-manifest.txt"; Flags: dontcopy
Source: "..\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\Απεγκατάσταση του {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
; Προαιρετική εισαγωγή (χωρίς nowait: παίζει πριν από την εκκίνηση· παραλείπεται και κλείνει μόνη της το αργότερο σε 22 δευτ.)
Filename: "{app}\{#AppExe}"; Parameters: "--installer-intro"; Description: "Προβολή της εισαγωγής του ΕΝΦΙΑ Pro (15 δευτ.)"; Flags: postinstall skipifsilent runasoriginaluser
Filename: "{app}\{#AppExe}"; Description: "Εκκίνηση του {#AppName}"; Flags: nowait postinstall skipifsilent
; Αυτόματη ενημέρωση από την ίδια την εφαρμογή (/SILENT /RELAUNCH=1): ανοίγει ξανά την εφαρμογή με τα δικαιώματα του χρήστη (όχι του διαχειριστή)
Filename: "{app}\{#AppExe}"; Flags: nowait runasoriginaluser; Check: RelaunchAfterUpdate

[Code]
function RepairRequested: Boolean;
begin
  Result := ExpandConstant('{param:REPAIR|0}') = '1';
end;

function MatchesRepairRegistration(const Dir: String): Boolean;
var
  Version, Location, Key: String;
begin
#ifdef IsolatedTest
  Key := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{B6E2C1D4-5A7F-4C3E-9D21-7E4A8F0C1B35}-isolated-test_is1';
  Result := RegQueryStringValue(HKCU, Key, 'DisplayVersion', Version) and
    RegQueryStringValue(HKCU, Key, 'InstallLocation', Location);
#else
  Key := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{B6E2C1D4-5A7F-4C3E-9D21-7E4A8F0C1B35}_is1';
  Result := not RegKeyExists(HKCU, Key) and
    RegQueryStringValue(HKLM64, Key, 'DisplayVersion', Version) and
    RegQueryStringValue(HKLM64, Key, 'InstallLocation', Location);
#endif
  if not Result then Exit;
  Result := (Version = '{#AppVersion}') and (Location <> '') and
    (CompareText(RemoveBackslashUnlessRoot(ExpandFileName(Location)),
      RemoveBackslashUnlessRoot(ExpandFileName(Dir))) = 0);
end;

function RelaunchAfterUpdate: Boolean;
begin
  Result := WizardSilent and (ExpandConstant('{param:RELAUNCH|0}') = '1');
end;

const
  RuntimeKey = 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App';
  RuntimeFile = 'dotnet-windowsdesktop-runtime.exe';

var
  Checked: Boolean;            // έχει γίνει ο έλεγχος .NET
  RuntimeNeeded: Boolean;      // απαιτείται εγκατάσταση/ενημέρωση
  InstalledVer: String;        // μεγαλύτερη εγκατεστημένη 11.x ('' αν δεν υπάρχει)
  LatestVer: String;           // τελευταία διαθέσιμη 11.x ('' αν δεν βρέθηκε/χωρίς δίκτυο)
  RuntimeInfo: String;         // κείμενο για τη σελίδα «Έτοιμο για εγκατάσταση»

// Σύγκριση εκδόσεων της μορφής 10.0.12: <0 αν A<B, 0 αν ίσες, >0 αν A>B
function CompareVer(const A, B: String): Integer;
var
  SA, SB: String;
  PA, PB, VA, VB: Integer;
begin
  Result := 0;
  SA := A; SB := B;
  while (Result = 0) and ((SA <> '') or (SB <> '')) do
  begin
    PA := Pos('.', SA); if PA = 0 then PA := Length(SA) + 1;
    PB := Pos('.', SB); if PB = 0 then PB := Length(SB) + 1;
    VA := StrToIntDef(Copy(SA, 1, PA - 1), 0);
    VB := StrToIntDef(Copy(SB, 1, PB - 1), 0);
    if VA < VB then Result := -1 else if VA > VB then Result := 1;
    Delete(SA, 1, PA); Delete(SB, 1, PB);
  end;
end;

// Μεγαλύτερη εγκατεστημένη έκδοση Desktop Runtime με major = 11 (αγνοεί preview)
function HighestInstalled: String;
var
  Names: TArrayOfString;
  I, P: Integer;
  S: String;
begin
  Result := '';
  if RegGetValueNames(HKLM, RuntimeKey, Names) then
    for I := 0 to GetArrayLength(Names) - 1 do
    begin
      S := Names[I];
      P := Pos('.', S);
      if (P > 1) and (Pos('-', S) = 0) and (StrToIntDef(Copy(S, 1, P - 1), 0) = {#RuntimeMajor}) then
        if (Result = '') or (CompareVer(S, Result) > 0) then Result := S;
    end;
end;

// Τελευταία διαθέσιμη έκδοση 11.x από τη Microsoft (κενό αν αποτύχει)
function FetchLatest: String;
var
  Content: AnsiString;
begin
  Result := '';
  try
    DownloadTemporaryFile('{#LatestUrl}', 'dotnet-latest.version', '', nil);
    if LoadStringFromFile(ExpandConstant('{tmp}\dotnet-latest.version'), Content) then
      Result := Trim(String(Content));
    if (Result <> '') and (StrToIntDef(Copy(Result, 1, Pos('.', Result) - 1), 0) <> {#RuntimeMajor}) then Result := '';
  except
    Result := '';
  end;
end;

procedure CheckRuntime;
begin
  if Checked then Exit;
  Checked := True;
  InstalledVer := HighestInstalled;
  LatestVer := FetchLatest;
  if InstalledVer = '' then
  begin
    RuntimeNeeded := True;
    if LatestVer <> '' then RuntimeInfo := 'Θα γίνει λήψη και εγκατάσταση του Microsoft .NET Desktop Runtime ' + LatestVer + ' (δεν βρέθηκε .NET {#RuntimeMajor}).'
    else RuntimeInfo := 'Θα γίνει λήψη και εγκατάσταση του Microsoft .NET Desktop Runtime {#RuntimeMajor} (δεν βρέθηκε στο σύστημα).';
  end
  else if (LatestVer <> '') and (CompareVer(InstalledVer, LatestVer) < 0) then
  begin
    RuntimeNeeded := True;
    RuntimeInfo := 'Θα γίνει ενημέρωση του Microsoft .NET Desktop Runtime από την έκδοση ' + InstalledVer + ' στη ' + LatestVer + '.';
  end
  else
  begin
    RuntimeNeeded := False;
    if LatestVer <> '' then RuntimeInfo := 'Το Microsoft .NET Desktop Runtime ' + InstalledVer + ' είναι ήδη ενημερωμένο.'
    else RuntimeInfo := 'Βρέθηκε το Microsoft .NET Desktop Runtime ' + InstalledVer + ' (δεν ήταν δυνατός ο έλεγχος για νεότερη έκδοση – δεν υπάρχει σύνδεση στο διαδίκτυο).';
  end;
end;

function UpdateReadyMemo(Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo, MemoComponentsInfo, MemoGroupInfo, MemoTasksInfo: String): String;
begin
  CheckRuntime;
  Result := MemoDirInfo + NewLine + NewLine;
  if MatchesRepairRegistration(WizardDirValue) then
    Result := Result + 'Επανεγκατάσταση / επιδιόρθωση της ίδιας έκδοσης. Τα δεδομένα χρήστη διατηρούνται.' + NewLine + NewLine;
  if MemoGroupInfo <> '' then Result := Result + MemoGroupInfo + NewLine + NewLine;
  if MemoTasksInfo <> '' then Result := Result + MemoTasksInfo + NewLine + NewLine;
  Result := Result + 'Προαπαιτούμενα:' + NewLine + Space + RuntimeInfo;
end;

function OnDownloadProgress(const Url, FileName: String; const Progress, ProgressMax: Int64): Boolean;
begin
  if ProgressMax > 0 then
  begin
    WizardForm.StatusLabel.Caption := 'Λήψη Microsoft .NET Desktop Runtime… ' + IntToStr(Progress * 100 div ProgressMax) + '%';
    WizardForm.ProgressGauge.Max := 100;
    WizardForm.ProgressGauge.Position := Progress * 100 div ProgressMax;
  end;
  Result := True;
end;

function PrepareRuntime(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
begin
  Result := '';
  CheckRuntime;
  if not RuntimeNeeded then Exit;
  try
    WizardForm.StatusLabel.Caption := 'Λήψη Microsoft .NET Desktop Runtime…';
    DownloadTemporaryFile('{#RuntimeUrl}', RuntimeFile, '', @OnDownloadProgress);
  except
    // Αν υπάρχει ήδη εγκατεστημένο .NET 11 (απλώς παλαιότερο), συνεχίζουμε· αλλιώς η εγκατάσταση δεν μπορεί να προχωρήσει.
    if InstalledVer <> '' then Exit;
    Result := 'Δεν ήταν δυνατή η λήψη του Microsoft .NET Desktop Runtime {#RuntimeMajor}.' + #13#10 +
      'Ελέγξτε τη σύνδεσή σας στο διαδίκτυο ή εγκαταστήστε το χειροκίνητα από https://dotnet.microsoft.com/download/dotnet/{#RuntimeMajor}.0 και εκτελέστε ξανά την εγκατάσταση.' + #13#10#13#10 + GetExceptionMessage;
    Exit;
  end;
  WizardForm.StatusLabel.Caption := 'Εγκατάσταση Microsoft .NET Desktop Runtime…';
  if not Exec(ExpandConstant('{tmp}\' + RuntimeFile), '/install /quiet /norestart', '', SW_SHOW, ewWaitUntilTerminated, ResultCode) then
    Result := 'Αποτυχία εκκίνησης του προγράμματος εγκατάστασης του .NET.'
  else if ResultCode = 3010 then
    NeedsRestart := True                                          // απαιτείται επανεκκίνηση
  else if (ResultCode <> 0) and (ResultCode <> 1638) then         // 1638 = υπάρχει ήδη νεότερη έκδοση
    Result := 'Η εγκατάσταση του Microsoft .NET Desktop Runtime απέτυχε (κωδικός ' + IntToStr(ResultCode) + ').';
end;

// ---------------------------------------------------------------------------
// Αυτόματη αναίρεση αποτυχημένης αναβάθμισης. Το Inno Setup σβήνει μόνο όσα αρχεία δημιούργησε, όχι όσα
// αντικατέστησε. Γι' αυτό κρατάμε αντίγραφο των αρχείων της εφαρμογής πριν την αντιγραφή. Το journal.txt
// γράφεται μόνο όταν το αντίγραφο είναι πλήρες· αν η εγκατάσταση διακοπεί απότομα, η επόμενη το επαναφέρει.
var
  RollbackDir, AppDir: String;
  BackupReady, Installed: Boolean;

function SafeRelative(const Name: String): Boolean;
begin
  Result := (Name <> '') and (Pos('..', Name) = 0) and (Pos(':', Name) = 0) and (Pos('/', Name) = 0) and (Name[1] <> '\');
end;

function SameFile(const A, B: String): Boolean;
begin
  Result := False;
  try
    Result := FileExists(A) and FileExists(B) and (GetSHA256OfFile(A) = GetSHA256OfFile(B));
  except
  end;
end;

// Επιστρέφει True μόνο αν επανήλθαν όλα· αλλιώς το αντίγραφο διατηρείται.
function RestoreFromJournal: Boolean;
var
  Names: TArrayOfString;
  I: Integer;
  Source, Target: String;
begin
  Result := LoadStringsFromFile(RollbackDir + '\journal.txt', Names);
  if not Result then Exit;
  for I := 0 to GetArrayLength(Names) - 1 do
  begin
    if not SafeRelative(Names[I]) then
    begin
      Log('Rollback: rejected entry ' + Names[I]);
      Result := False;
      Continue;
    end;
    Source := RollbackDir + '\files\' + Names[I];
    Target := AppDir + '\' + Names[I];
    if SameFile(Source, Target) then Continue;
    ForceDirectories(ExtractFileDir(Target));
    if CopyFile(Source, Target, False) then Log('Rollback: restored ' + Names[I])
    else
    begin
      Log('Rollback: FAILED to restore ' + Names[I]);
      Result := False;
    end;
  end;
  if Result then
  begin
    DeleteFile(RollbackDir + '\journal.txt');
    DelTree(RollbackDir, True, True, True);
    Log('Rollback: previous installation restored');
  end
  else Log('Rollback: incomplete, backup kept in ' + RollbackDir);
end;

function BackupPrevious: String;
var
  Names, Saved: TArrayOfString;
  I, N, Count: Integer;
  Source, Target: String;
begin
  Result := '';
  AppDir := RemoveBackslashUnlessRoot(ExpandConstant('{app}'));
  RollbackDir := AppDir + '.rollback';
  if FileExists(RollbackDir + '\journal.txt') then
  begin
    Log('Rollback: interrupted installation found, recovering first');
    if not RestoreFromJournal then
    begin
      Result := 'Μια προηγούμενη εγκατάσταση διακόπηκε και δεν ήταν δυνατό να αναιρεθεί. Κλείστε την εφαρμογή και δοκιμάστε ξανά. Το αντίγραφο βρίσκεται στο: ' + RollbackDir;
      Exit;
    end;
  end;
  if not FileExists(AppDir + '\{#AppExe}') and not MatchesRepairRegistration(AppDir) then Exit;   // νέα εγκατάσταση
  DelTree(RollbackDir + '\files', True, True, True);    // ημιτελές παλιό αντίγραφο χωρίς journal
  ExtractTemporaryFile('rollback-manifest.txt');
  if not LoadStringsFromFile(ExpandConstant('{tmp}\rollback-manifest.txt'), Names) then
  begin
    Result := 'Δεν διαβάστηκε η λίστα αρχείων της εγκατάστασης.';
    Exit;
  end;
  N := GetArrayLength(Names);
  SetArrayLength(Names, N + 2);
  Names[N] := 'unins000.exe';
  Names[N + 1] := 'unins000.dat';
  SetArrayLength(Saved, N + 2);
  Count := 0;
  for I := 0 to N + 1 do
  begin
    Source := AppDir + '\' + Names[I];
    if not SafeRelative(Names[I]) or not FileExists(Source) then Continue;
    Target := RollbackDir + '\files\' + Names[I];
    ForceDirectories(ExtractFileDir(Target));
    if not CopyFile(Source, Target, False) then
    begin
      Result := 'Δεν ήταν δυνατό να κρατηθεί αντίγραφο της τωρινής εγκατάστασης (' + Names[I] + '). Δεν άλλαξε τίποτα.';
      Exit;
    end;
    Saved[Count] := Names[I];
    Count := Count + 1;
  end;
  SetArrayLength(Saved, Count);
  if not SaveStringsToUTF8File(RollbackDir + '\journal.txt', Saved, False) then
  begin
    Result := 'Δεν ήταν δυνατό να καταγραφεί το αντίγραφο ασφαλείας. Δεν άλλαξε τίποτα.';
    Exit;
  end;
  BackupReady := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if RepairRequested and not MatchesRepairRegistration(WizardDirValue) then
  begin
    Log('ENFIA_REPAIR_REGISTRATION_MISMATCH');
    Result := 'Η επιδιόρθωση απαιτεί εγκατάσταση της ίδιας έκδοσης στον καταχωρισμένο φάκελο.';
    Exit;
  end;
  if RepairRequested then Log('ENFIA_REPAIR_MATCHED_REGISTRATION');
#ifdef IsolatedTest
  Result := '';
#else
  Result := PrepareRuntime(NeedsRestart);
#endif
  if Result = '' then Result := BackupPrevious;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    Installed := True;
    if BackupReady then
    begin
      DeleteFile(RollbackDir + '\journal.txt');
      DelTree(RollbackDir, True, True, True);
    end;
  end;
end;

procedure DeinitializeSetup;
begin
  if BackupReady and not Installed then RestoreFromJournal;
end;
