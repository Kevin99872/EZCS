@echo off
rem Double-click entry point. The execution policy change applies to this one run only.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0install-languages.ps1" %*
set EZCS_EXIT=%ERRORLEVEL%
if "%~1"=="" pause
exit /b %EZCS_EXIT%
