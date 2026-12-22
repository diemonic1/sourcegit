@echo off
rem Updates SK1.png - SK5.png in the "screenshots" folder. Requires Python 3.12+ and Pillow.
rem Usage: make-screenshots.bat [SourceGit.exe] [output folder]
setlocal
set "ROOT=%~dp0..\.."
set "EXE=%~1"
set "OUT=%~2"
if "%EXE%"=="" set "EXE=%ROOT%\build\SourceGit\SourceGit.exe"
if "%OUT%"=="" set "OUT=%ROOT%\screenshots"
set PYTHONDONTWRITEBYTECODE=1
python "%~dp0shoot.py" --exe "%EXE%" --out "%OUT%"
set "CODE=%ERRORLEVEL%"
if not "%CODE%"=="0" echo Failed. Old screenshots are kept.
if "%~1"=="" pause
exit /b %CODE%
