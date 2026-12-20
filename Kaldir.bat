@echo off
setlocal
set "EC_EXE=%ProgramFiles%\Eclipse Connection\EclipseConnection.exe"
if defined ProgramW6432 set "EC_EXE=%ProgramW6432%\Eclipse Connection\EclipseConnection.exe"
if not exist "%EC_EXE%" (
    echo Eclipse Connection bu bilgisayarda kurulu degil.
    pause
    exit /b 1
)
start "" "%EC_EXE%" --uninstall
endlocal
