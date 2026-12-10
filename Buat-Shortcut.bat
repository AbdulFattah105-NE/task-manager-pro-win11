@echo off
title Buat Shortcut Task Manager Pro
cd /d "%~dp0"
echo Membuat ikon dan shortcut lokal "Task Manager Pro"...
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
echo.
if %errorlevel% equ 0 (
    echo Selesai! Sekarang kamu bisa buka lewat "Task Manager Pro" di folder ini.
) else (
    echo Gagal membuat shortcut. Cek pesan error di atas.
)
pause
