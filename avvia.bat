@echo off
rem YA-ROT - al primo avvio compila, poi avvia
cd /d "%~dp0"
if not exist pubblica\win-x64\YA-ROT.exe call compila.bat
start "" pubblica\win-x64\YA-ROT.exe
