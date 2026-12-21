@echo off
rem Build ReaderMe (Release) and start it.
setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [ERROR] .NET SDK not found. Install .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0
    pause
    exit /b 1
)

tasklist /fi "imagename eq ReaderMe.exe" | find /i "ReaderMe.exe" >nul
if not errorlevel 1 (
    echo [ERROR] ReaderMe is running. Close it first, then run this script again.
    pause
    exit /b 1
)

echo Building ReaderMe...
dotnet build ReaderMe.sln -c Release -nologo -v minimal
if errorlevel 1 (
    echo [ERROR] Build failed.
    pause
    exit /b 1
)

echo Starting ReaderMe...
start "" "%~dp0ReaderMe\bin\Release\net10.0-windows\ReaderMe.exe"
endlocal
