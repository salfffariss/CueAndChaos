@echo off
setlocal
call "%~dp0BukaEditor.cmd" --play
if errorlevel 1 (
    echo Game belum bisa dibuka. Periksa pesan di atas atau baca README.md.
    pause
    exit /b 1
)
