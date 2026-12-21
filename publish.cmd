@echo off
rem Publish ReaderMe as a single self-contained exe into the "publish" folder.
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

echo Publishing ReaderMe to "%~dp0publish" ...
dotnet publish ReaderMe\ReaderMe.csproj -p:PublishProfile=SingleFile -nologo -v minimal
if errorlevel 1 (
    echo [ERROR] Publish failed.
    pause
    exit /b 1
)

echo.
echo Done: %~dp0publish\ReaderMe.exe
if /i not "%~1"=="/q" explorer "%~dp0publish"
endlocal
