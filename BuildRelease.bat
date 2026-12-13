@echo off
rem ---------------------------------------------------------------------------------------------
rem BuildRelease.bat  (D:\repos\DcsTtsRelay\)
rem 2026-12-12 (George): rebuilds DCS TTS Relay in RELEASE, which also publishes both standalones (the csproj's
rem PublishSingleFiles target does that after a Release build):
rem   publish\self-contained\DcsTtsRelay.exe        (.NET included)
rem   publish\framework-dependent\DcsTtsRelay.exe   (needs the .NET 9 Desktop Runtime)
rem and copies the framework-dependent one to Saved Games\DCS\GreenFlashSoftware\Apps\ (StartDCS.ps1 / the launcher
rem start that copy). Uses "dotnet build" (no Visual Studio needed).
rem ---------------------------------------------------------------------------------------------
setlocal
cd /d "%~dp0"

rem /FO CSV: the table format cuts image names to 25 characters
tasklist /FI "IMAGENAME eq DcsTtsRelay.exe" /FO CSV /NH 2>nul | find /I "DcsTtsRelay.exe" >nul
if not errorlevel 1 (
    echo DCS TTS Relay is running -- close it first ^(it locks its files^).
    pause
    exit /b 1
)

echo Rebuilding DCS TTS Relay in Release ...
dotnet build "DcsTtsRelay\DcsTtsRelay.csproj" -c Release --no-incremental -nologo -v minimal
if errorlevel 1 (
    echo.
    echo BUILD FAILED -- see the errors above.
    pause
    exit /b 1
)

echo.
echo Build OK. The standalones:
dir /T:W "publish\self-contained\DcsTtsRelay.exe" "publish\framework-dependent\DcsTtsRelay.exe" | find "DcsTtsRelay.exe"

echo.
echo The copy in the apps folder:
dir /T:W "%USERPROFILE%\Saved Games\DCS\GreenFlashSoftware\Apps\DcsTtsRelay.exe" | find "DcsTtsRelay.exe"

echo.
pause
endlocal
