@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0dosyalar\yama.ps1" -Islem kaldir
echo.
pause
