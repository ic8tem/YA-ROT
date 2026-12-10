@echo off
rem YA-ROT - compila per Windows 64 bit (un solo exe in pubblica\win-x64). Serve il .NET 8 SDK.
setlocal
cd /d "%~dp0"
where dotnet >nul 2>&1 || (echo Serve il .NET 8 SDK: https://dotnet.microsoft.com/download & pause & exit /b 1)
dotnet publish YA-ROT.csproj -c Release -r win-x64 --self-contained true -o pubblica\win-x64 || (pause & exit /b 1)
echo.
echo Fatto: pubblica\win-x64\YA-ROT.exe
pause
