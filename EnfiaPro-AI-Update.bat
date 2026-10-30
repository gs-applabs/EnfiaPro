@echo off
setlocal EnableExtensions EnableDelayedExpansion
chcp 65001 >nul
title ENFIA Pro - Ενημέρωση κανόνων με Claude
rem ============================================================================================
rem  ΕΝΦΙΑ Pro - Ενημέρωση κανόνων με Claude (Pro/Max μέσω Claude Code, ή δωρεάν μέσω claude.ai)
rem  Χρήση:  διπλό κλικ  (ή:  EnfiaPro-AI-Update.bat "<φάκελος πακέτου>"  -  το καλεί και η εφαρμογή)
rem  Τίποτα δεν αλλάζει στους κανόνες χωρίς τη δική σας έγκριση μέσα στην εφαρμογή.
rem ============================================================================================
set "PKG=%~1"
set "AIDIR=%APPDATA%\EnfiaPro\ai-update"
set "PATH=%PATH%;%USERPROFILE%\.local\bin;%APPDATA%\npm"

rem --- Εύρεση της εφαρμογής ---
set "EXE="
for %%P in ("%~dp0EnfiaPro.exe" "%~dp0publish\EnfiaPro.exe" "%ProgramFiles%\EnfiaPro\EnfiaPro.exe" "%LOCALAPPDATA%\Programs\EnfiaPro\EnfiaPro.exe") do if not defined EXE if exist "%%~P" set "EXE=%%~P"
if not defined EXE (
  echo Δεν βρέθηκε το EnfiaPro.exe. Τοποθετήστε αυτό το αρχείο στον φάκελο της εφαρμογής.
  pause & exit /b 1
)

rem --- Έλεγχος μόνο εργαλείων (χωρίς αλλαγές):  EnfiaPro-AI-Update.bat /check ---
if /i "%~1"=="/check" goto :check

rem --- Πακέτο ανάλυσης ---
if defined PKG if exist "%PKG%\INSTRUCTIONS.md" goto :menu
echo.
echo [1/2] Έλεγχος νέων νόμων και δημιουργία πακέτου ανάλυσης (απαιτεί σύνδεση στο διαδίκτυο, έως λίγα λεπτά)...
start /wait "" "%EXE%" --ai-package
set "PKG="
if exist "%AIDIR%\latest.txt" set /p PKG=<"%AIDIR%\latest.txt"
if not defined PKG (
  echo Δεν δημιουργήθηκε πακέτο. Δοκιμάστε από την εφαρμογή: Βάση κανόνων - Ενημέρωση κανόνων με Claude.
  pause & exit /b 1
)
if not exist "%PKG%\INSTRUCTIONS.md" (
  echo Το πακέτο δεν βρέθηκε: %PKG%
  pause & exit /b 1
)

:menu
echo.
echo ==========================================================
echo   ΕΝΦΙΑ Pro - Ενημέρωση κανόνων με Claude
echo   Πακέτο: %PKG%
echo ==========================================================
echo   1. Αυτόματη ανάλυση με Claude Code  ^(απαιτεί συνδρομή Pro ή Max^)
echo   2. Δωρεάν σχέδιο: αντιγραφή κειμένου και άνοιγμα του claude.ai
echo   3. Άνοιγμα φακέλου πακέτου
echo   4. Έλεγχος και εφαρμογή αποτελέσματος στην εφαρμογή
echo   0. Έξοδος
echo.
set "CH="
set /p "CH=Επιλογή: "
if "%CH%"=="1" goto :code
if "%CH%"=="2" goto :free
if "%CH%"=="3" ( start "" explorer "%PKG%" & goto :menu )
if "%CH%"=="4" goto :import
if "%CH%"=="0" exit /b 0
goto :menu

:free
powershell -NoProfile -Command "Get-Content -Raw -Encoding UTF8 -LiteralPath '%PKG%\PASTE_TO_CLAUDE.md' | Set-Clipboard"
echo.
echo Το κείμενο αντιγράφηκε στο πρόχειρο.
echo   1. Ανοίγει το claude.ai: συνδεθείτε με το email σας ^(δωρεάν λογαριασμός επαρκεί^).
echo   2. Ξεκινήστε νέα συνομιλία, επικολλήστε ^(Ctrl+V^) και στείλτε.
echo   3. Αντιγράψτε ολόκληρη την απάντηση του Claude.
echo   4. Στην εφαρμογή: Βάση κανόνων - Ενημέρωση κανόνων με Claude - επικολλήστε στο βήμα 2 - Έλεγχος αλλαγών - Εφαρμογή.
echo Αν το δωρεάν σχέδιο δεν χωράει όλο το κείμενο, ανεβάστε αντί γι' αυτό τα αρχεία του φακέλου ^(INSTRUCTIONS.md, SCHEMA.md, alerts.md, laws\*^).
start "" "https://claude.ai/new"
pause
goto :menu

:code
call :ensure_claude || goto :menu
call :ensure_login || goto :menu
echo.
echo Ανάλυση με Claude Code... Μπορεί να πάρει 5-20 λεπτά ανάλογα με τον αριθμό των νόμων. Μην κλείσετε το παράθυρο.
pushd "%PKG%"
if exist rules.patch.json ren rules.patch.json rules.patch.%RANDOM%.old
call claude -p "Read INSTRUCTIONS.md in the current folder and follow it exactly. Write rules.patch.json and REPORT.md in the current folder." --permission-mode acceptEdits --allowedTools "Read,Write,Edit,Glob,Grep" > claude-log.txt 2>&1
set "RC=%ERRORLEVEL%"
popd
if not exist "%PKG%\rules.patch.json" (
  echo.
  echo Το Claude δεν παρήγαγε αρχείο αλλαγών ^(κωδικός %RC%^). Δείτε: %PKG%\claude-log.txt
  echo Αν το μήνυμα αναφέρει ότι ο λογαριασμός δεν περιλαμβάνει Claude Code ^(π.χ. δωρεάν σχέδιο^), χρησιμοποιήστε την επιλογή 2.
  pause
  goto :menu
)
echo.
echo Ολοκληρώθηκε. Η αναφορά είναι στο %PKG%\REPORT.md
if exist "%PKG%\REPORT.md" start "" notepad "%PKG%\REPORT.md"
goto :import

:import
set "PATCH=%PKG%\rules.patch.json"
if not exist "%PATCH%" (
  echo Δεν υπάρχει rules.patch.json στο πακέτο. Στην εφαρμογή μπορείτε να επικολλήσετε την απάντηση του Claude.
  start "" "%EXE%"
  pause & goto :menu
)
echo Ανοίγει η εφαρμογή με τον έλεγχο αλλαγών. Ελέγξτε τις αλλαγές με το ΦΕΚ και πατήστε Εφαρμογή μόνο αν συμφωνούν.
start "" "%EXE%" --ai-import "%PATCH%"
exit /b 0

rem ---------------------------------------------------------------------------------------------
:ensure_claude
where claude >nul 2>&1 && exit /b 0
echo.
echo Δεν βρέθηκε το Claude Code στον υπολογιστή.
echo   1. Άνοιγμα των επίσημων οδηγιών εγκατάστασης της Anthropic ^(εγκαταστήστε και ξανανοίξτε αυτό το παράθυρο^)
echo   2. Εγκατάσταση με npm ^(απαιτεί Node.js^)
echo   0. Άκυρο
set "IC="
set /p "IC=Επιλογή: "
if "%IC%"=="1" start "" "https://docs.claude.com/en/docs/claude-code/setup"
if "%IC%"=="2" call npm install -g @anthropic-ai/claude-code
where claude >nul 2>&1 && exit /b 0
echo Δεν ολοκληρώθηκε η εγκατάσταση. Κλείστε και ξανανοίξτε αυτό το παράθυρο μετά την εγκατάσταση, ή δείτε την οδηγία στο εγχειρίδιο.
pause
exit /b 1

:ensure_login
call claude auth status 2>nul | findstr /c:"\"loggedIn\": true" >nul && exit /b 0
echo.
echo Δεν υπάρχει σύνδεση με λογαριασμό Claude. Θα ανοίξει ο περιηγητής για σύνδεση ^(λογαριασμός Pro ή Max^).
set "EMAIL="
set /p "EMAIL=Το email του λογαριασμού Claude σας: "
if defined EMAIL ( call claude auth login --claudeai --email "%EMAIL%" ) else ( call claude auth login --claudeai )
call claude auth status 2>nul | findstr /c:"\"loggedIn\": true" >nul && exit /b 0
echo Η σύνδεση δεν ολοκληρώθηκε.
pause
exit /b 1

:check
echo Εφαρμογή: %EXE%
where claude >nul 2>&1 && ( echo Claude Code: βρέθηκε ) || echo Claude Code: ΔΕΝ βρέθηκε
call claude auth status 2>nul | findstr /c:"\"loggedIn\": true" >nul && ( echo Σύνδεση: ναι ) || echo Σύνδεση: όχι
if exist "%AIDIR%\latest.txt" ( set /p LP=<"%AIDIR%\latest.txt" & echo Τελευταίο πακέτο: !LP! ) else echo Τελευταίο πακέτο: κανένα
exit /b 0
