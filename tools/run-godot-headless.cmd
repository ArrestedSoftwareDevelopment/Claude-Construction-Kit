@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0run-godot-headless.ps1" %*
exit /b %ERRORLEVEL%
