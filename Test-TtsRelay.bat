@echo off
rem Sends a test message to the DCS TTS Relay. Optional: Test-TtsRelay.bat "your text"
if "%~1"=="" (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Test-TtsRelay.ps1"
) else (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Test-TtsRelay.ps1" -Text "%~1"
)
pause
