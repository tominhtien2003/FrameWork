@echo off
setlocal
pushd "%~dp0" || exit /b 1
pwsh.exe -NoProfile -File ".\Setup.ps1" %*
set "rc=%errorlevel%"
if not "%rc%"=="0" echo Check the error above. Requires PowerShell 7 in PATH.
popd
if "%~1"=="" pause
exit /b %rc%
