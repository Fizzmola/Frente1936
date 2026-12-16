@echo off
setlocal
chcp 65001 >nul
cd /d "%~dp0..\.."
set "PY="
py -3 -c "import sys; sys.exit(sys.version_info < (3, 9))" >nul 2>&1 && set "PY=py -3"
if not defined PY python -c "import sys; sys.exit(sys.version_info < (3, 9))" >nul 2>&1 && set "PY=python"
if not defined PY (
  echo Falta Python 3.9 o posterior. Es gratuito y no necesita administrador:
  echo   winget install --id Python.Python.3.13 --scope user
  echo Despues abre una ventana nueva y repite.
  pause
  exit /b 2
)
where git >nul 2>&1
if errorlevel 1 (
  echo Falta Git. Instalalo con: winget install --id Git.Git
  pause
  exit /b 2
)
%PY% tools\orchestrator\gestor.py %*
set "RC=%ERRORLEVEL%"
echo.
pause
exit /b %RC%
