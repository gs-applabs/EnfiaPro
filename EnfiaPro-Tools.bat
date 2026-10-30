@echo off
setlocal EnableExtensions
chcp 65001 >nul
cd /d "%~dp0"
title ENFIA Pro - Εργαλεία
set "PROJ=EnfiaPro.csproj"
set "PUB=%~dp0publish"
set "REL=%~dp0release"

rem --- Έκδοση από το .csproj ---
set "VER=1.0.0"
for /f "usebackq delims=" %%v in (`powershell -NoProfile -Command "(Select-String -Path '%PROJ%' -Pattern '<Version>([^<]+)</Version>').Matches[0].Groups[1].Value"`) do set "VER=%%v"

rem --- Μη διαδραστική χρήση:  EnfiaPro-Tools.bat run ^| build ^| release ^| selfcontained ^| installer ^| all ---
if /i "%~1"=="run"           call :run           & goto end
if /i "%~1"=="build"         call :build         & goto end
if /i "%~1"=="release"       call :release       & goto end
if /i "%~1"=="selfcontained" call :selfcontained & goto end
if /i "%~1"=="installer"     call :installer     & goto end
if /i "%~1"=="all"           call :all           & goto end
if /i "%~1"=="bump"          call :bump "%~2"    & goto end

:menu
cls
echo ==========================================================
echo    ENFIA Pro  -  Έκδοση %VER%   ^(.NET 10^)
echo ==========================================================
echo.
echo   1. Εκκίνηση εφαρμογής
echo   2. Compile ^(Release build, χωρίς publish^)
echo   3. Release ^(publish, απαιτεί .NET 10 Runtime στον υπολογιστή^)
echo   4. Release self-contained ^(χωρίς προαπαιτούμενα, ~70 MB^)
echo   5. Compile installer ^(Inno Setup^)
echo   6. ΟΛΑ: Release + Installer
echo   7. Άνοιγμα φακέλου release
echo   8. Αύξηση έκδοσης ^(patch / minor / major^)
echo   0. Έξοδος
echo.
set "CH="
set /p "CH=Επιλογή: "
if "%CH%"=="1" call :run
if "%CH%"=="2" call :build
if "%CH%"=="3" call :release
if "%CH%"=="4" call :selfcontained
if "%CH%"=="5" call :installer
if "%CH%"=="6" call :all
if "%CH%"=="7" call :openrel
if "%CH%"=="8" call :bumpmenu
if "%CH%"=="0" goto end
echo.
pause
goto menu

rem ===================== Υπορουτίνες =====================
:checksdk
where dotnet >nul 2>nul
if errorlevel 1 goto nosdk
dotnet --list-sdks | findstr /b /c:"10." >nul
if errorlevel 1 goto nosdk
exit /b 0
:nosdk
echo.
echo [ΣΦΑΛΜΑ] Δεν βρέθηκε το .NET 10 SDK.
echo Κατεβάστε το από https://dotnet.microsoft.com/download/dotnet/10.0
exit /b 1

:run
if exist "%PUB%\EnfiaPro.exe" goto runpub
call :checksdk || exit /b 1
echo Εκκίνηση από τον πηγαίο κώδικα...
dotnet run --project "%PROJ%" -c Release
exit /b %errorlevel%
:runpub
echo Εκκίνηση από publish\EnfiaPro.exe ...
start "" "%PUB%\EnfiaPro.exe"
exit /b 0

:build
call :checksdk || exit /b 1
echo Compile - Release...
dotnet build "%PROJ%" -c Release
if errorlevel 1 goto failed
echo [ΟΚ] Το compile ολοκληρώθηκε.
exit /b 0

:release
call :checksdk || exit /b 1
if exist "%PUB%" rmdir /s /q "%PUB%"
echo Release publish - framework-dependent, win-x64...
dotnet publish "%PROJ%" -c Release -r win-x64 --self-contained false -o "%PUB%"
if errorlevel 1 goto failed
echo [ΟΚ] Αρχεία στο: %PUB%
exit /b 0

:selfcontained
call :checksdk || exit /b 1
if exist "%PUB%" rmdir /s /q "%PUB%"
echo Release publish - self-contained, win-x64...
dotnet publish "%PROJ%" -c Release -r win-x64 --self-contained true -o "%PUB%"
if errorlevel 1 goto failed
echo [ΟΚ] Αρχεία στο: %PUB%
echo ΠΡΟΣΟΧΗ: ο installer ελέγχει και κατεβάζει .NET 10 Runtime ακόμη και με self-contained έκδοση.
exit /b 0

:installer
if exist "%PUB%\EnfiaPro.exe" goto haspub
echo Δεν υπάρχει publish. Γίνεται πρώτα Release...
call :release || exit /b 1
:haspub
set "ISCC="
if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if exist "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LocalAppData%\Programs\Inno Setup 6\ISCC.exe"
if not defined ISCC goto noinno
echo Compile installer - Inno Setup...
"%ISCC%" "/DAppVersion=%VER%" "installer\EnfiaPro.iss"
if errorlevel 1 goto failed
if not exist "%REL%" mkdir "%REL%"
copy /y "installer\output\EnfiaPro-Setup-%VER%.exe" "%REL%\" >nul
echo [ΟΚ] Installer: %REL%\EnfiaPro-Setup-%VER%.exe
exit /b 0
:noinno
echo.
echo [ΣΦΑΛΜΑ] Δεν βρέθηκε το Inno Setup 6 - ISCC.exe.
echo Κατεβάστε το από https://jrsoftware.org/isdl.php
exit /b 1

:all
call :release || exit /b 1
call :installer || exit /b 1
echo.
echo [ΟΚ] Ολοκληρώθηκε: Release + Installer, έκδοση %VER%
exit /b 0

:openrel
if not exist "%REL%" mkdir "%REL%"
start "" "%REL%"
exit /b 0

:bumpmenu
set "KIND="
set /p "KIND=Είδος αύξησης (patch/minor/major): "
call :bump "%KIND%"
exit /b 0

:bump
set "KIND=%~1"
if "%KIND%"=="" set "KIND=patch"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0installer\bump.ps1" -Kind "%KIND%"
exit /b %errorlevel%

:failed
echo.
echo [ΣΦΑΛΜΑ] Η διαδικασία απέτυχε. Δείτε τα μηνύματα παραπάνω.
exit /b 1

:end
endlocal
