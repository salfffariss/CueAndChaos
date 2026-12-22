@echo off
setlocal
set "GODOT_DIR=%USERPROFILE%\Documents\Codex\Tools\Godot_v4.7.2-stable_mono_win64"
if not defined GODOT_EXE set "GODOT_EXE=%GODOT_DIR%\Godot_v4.7.2-stable_mono_win64_console.exe"
if not exist "%GODOT_EXE%" (
    echo Atur GODOT_EXE atau impor project.godot di Godot 4.7.2 .NET.
    pause
    exit /b 1
)
if /i "%~1"=="--check" goto check
set "EDITOR=%GODOT_EXE:_console.exe=.exe%"
if not exist "%EDITOR%" set "EDITOR=%GODOT_EXE%"
start "" "%EDITOR%" --editor --path "%~dp0."
exit /b
:check
"%GODOT_EXE%" --headless --path "%~dp0." --import
if errorlevel 1 exit /b 1
"%GODOT_EXE%" --headless --path "%~dp0." --build-solutions --quit
if errorlevel 1 exit /b 1
if exist "%~dp0tests\CheckModels.tscn" (
    "%GODOT_EXE%" --headless --path "%~dp0." res://tests/CheckModels.tscn --quit-after 90
    if errorlevel 1 exit /b 1
)
"%GODOT_EXE%" --headless --path "%~dp0." --quit-after 10
exit /b %ERRORLEVEL%
