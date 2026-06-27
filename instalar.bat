@echo off
:: ============================================================
::  League Displays — Instalador de webapp local
::  Requiere ejecutar como Administrador
:: ============================================================

net session >nul 2>&1
if %errorLevel% neq 0 (
    echo.
    echo  [!] Ejecuta este archivo como Administrador.
    echo      Clic derecho ^> "Ejecutar como administrador"
    echo.
    pause
    exit /b 1
)

echo.
echo  ============================================
echo   League Displays - Instalador
echo  ============================================
echo.

:: ── Paso 1: Copiar webapp a AppData Local ────────────────────
set "DEST_L=%LOCALAPPDATA%\LolScreenSaver\screensaver\webapp"
set "DEST_R=%APPDATA%\LolScreenSaver\screensaver\webapp"
set "SRC=%~dp0webapp"

echo  [1/3] Copiando webapp (Local AppData)...
if not exist "%DEST_L%" mkdir "%DEST_L%"
xcopy /E /I /Y "%SRC%" "%DEST_L%" >nul
echo       OK ^> %DEST_L%

echo  [2/3] Copiando webapp (Roaming AppData, por si acaso)...
if not exist "%DEST_R%" mkdir "%DEST_R%"
xcopy /E /I /Y "%SRC%" "%DEST_R%" >nul
echo       OK ^> %DEST_R%

:: ── Paso 2: Bloquear dominios remotos en hosts ───────────────
set "HOSTS=%SystemRoot%\System32\drivers\etc\hosts"
echo  [3/3] Bloqueando servidor remoto de Riot en hosts...

findstr /C:"screensaver.riotgames.com" "%HOSTS%" >nul 2>&1
if %errorLevel% neq 0 (
    echo. >> "%HOSTS%"
    echo # League Displays - forzar webapp local >> "%HOSTS%"
    echo 0.0.0.0  screensaver.riotgames.com >> "%HOSTS%"
    echo 0.0.0.0  screensavers.riotgames.com >> "%HOSTS%"
    echo       OK - Dominios bloqueados
) else (
    echo       OK - Ya estaban bloqueados
)

ipconfig /flushdns >nul
echo       Cache DNS limpiada

echo.
echo  ============================================
echo   Instalacion completada!
echo.
echo   La webapp local ya esta en su lugar.
echo   Abre LeagueDisplays.exe normalmente.
echo  ============================================
echo.
pause
