@echo off
setlocal
if not defined GODOT_EXE set "GODOT_EXE=%USERPROFILE%\Documents\Codex\Tools\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
if not exist "%GODOT_EXE%" (
    echo Atur GODOT_EXE atau impor project.godot di Godot 4.7.2 .NET.
    exit /b 1
)
set "EDITOR=%GODOT_EXE:_console.exe=.exe%"
if not exist "%EDITOR%" set "EDITOR=%GODOT_EXE%"
if /i "%~1"=="--check" goto prepare
if /i "%~1"=="--play" goto prepare
start "" "%EDITOR%" --editor --path "%~dp0."
exit /b 0

:prepare
echo Menyiapkan Cue ^& Chaos ...
dotnet build "%~dp0CueAndChaos.sln" --nologo --verbosity quiet
if errorlevel 1 exit /b 1
"%GODOT_EXE%" --headless --path "%~dp0." --import
if errorlevel 1 exit /b 1
if /i "%~1"=="--play" (
    start "" "%EDITOR%" --path "%~dp0."
    exit /b
)
for %%T in (CheckModels CheckPhysics CheckPhysicsAudit MeasureRoll CheckRules CheckPlay CheckDuel CheckWalk CheckClub) do (
    "%GODOT_EXE%" --headless --path "%~dp0." --fixed-fps 60 --quit-after 2800 res://tests/%%T.tscn
    if errorlevel 1 exit /b 1
)
"%GODOT_EXE%" --headless --path "%~dp0." --quit-after 10
exit /b %ERRORLEVEL%
