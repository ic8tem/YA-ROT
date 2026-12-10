@echo off
rem YA-ROT - compila per Windows 7 SP1, 8 e 8.1 (.NET 6, 32 e 64 bit). Serve il .NET 8 SDK (compila anche per .NET 6).
setlocal
cd /d "%~dp0"
dotnet publish YA-ROT.csproj -c Release -r win-x64 --self-contained true -p:Windows7=true -o pubblica\win7-x64 || (pause & exit /b 1)
dotnet publish YA-ROT.csproj -c Release -r win-x86 --self-contained true -p:Windows7=true -o pubblica\win7-x86 || (pause & exit /b 1)
echo Fatto: pubblica\win7-x64 e pubblica\win7-x86
pause
