@echo off
setlocal
py -3 "%~dp0benchmarks\run.py" %*
if not "%1"=="" goto fin
pause
:fin
