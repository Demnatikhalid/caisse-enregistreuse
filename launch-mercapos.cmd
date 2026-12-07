@echo off
setlocal
if exist "%~dp0publish\MercaPOS.Desktop\MercaPOS.Desktop.exe" (
    start "" "%~dp0publish\MercaPOS.Desktop\MercaPOS.Desktop.exe"
) else (
    set "DOTNET_ROOT=%LOCALAPPDATA%\Microsoft\dotnet"
    set "PATH=%LOCALAPPDATA%\Microsoft\dotnet;%PATH%"
    start "" "%~dp0src\MercaPOS.Desktop\bin\Release\net10.0-windows\MercaPOS.Desktop.exe"
)
