@echo off
:: ============================================================
::  League Displays — Compilar e instalar screensaver propio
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

set "DIR=%~dp0"
set "CS=%DIR%LeagueDisplaysNew.cs"
set "SCR=%DIR%LeagueDisplaysNew.scr"

echo.
echo  ============================================
echo   League Displays - Compilador / Instalador
echo  ============================================
echo.

:: ── Buscar csc.exe (.NET Framework) ─────────────────────────
set "CSC="
for %%v in (4.0.30319 3.5 2.0.50727) do (
    if exist "%SystemRoot%\Microsoft.NET\Framework64\v%%v\csc.exe" (
        set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v%%v\csc.exe"
        goto :found
    )
    if exist "%SystemRoot%\Microsoft.NET\Framework\v%%v\csc.exe" (
        set "CSC=%SystemRoot%\Microsoft.NET\Framework\v%%v\csc.exe"
        goto :found
    )
)

:found
if "%CSC%"=="" (
    echo  [ERROR] No se encontro csc.exe (.NET Framework).
    echo          Instala .NET Framework 4 desde microsoft.com
    pause
    exit /b 1
)
echo  [1/3] Compilador: %CSC%

:: ── Compilar ─────────────────────────────────────────────────
echo  [2/3] Compilando LeagueDisplaysNew.scr...

"%CSC%" /target:winexe /out:"%SCR%" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "%CS%" >"%DIR%build_log.txt" 2>&1

if not exist "%SCR%" (
    echo  [ERROR] Fallo la compilacion. Revisa build_log.txt
    echo.
    type "%DIR%build_log.txt"
    pause
    exit /b 1
)
echo       OK - Compilado en: %SCR%

:: ── Registrar como screensaver del sistema ───────────────────
echo  [3/3] Registrando como screensaver...

reg add "HKCU\Control Panel\Desktop" /v SCRNSAVE.EXE /t REG_SZ /d "%SCR%" /f >nul
reg add "HKCU\Control Panel\Desktop" /v ScreenSaveActive /t REG_SZ /d "1" /f >nul
reg add "HKCU\Control Panel\Desktop" /v ScreenSaveTimeOut /t REG_SZ /d "300" /f >nul

echo       OK - Registrado. Timeout: 5 minutos

:: ── Revertir bloqueo de hosts si existia ─────────────────────
set "HOSTS=%SystemRoot%\System32\drivers\etc\hosts"
findstr /C:"screensaver.riotgames.com" "%HOSTS%" >nul 2>&1
if %errorLevel% equ 0 (
    echo.
    echo  [+] Eliminando bloqueo anterior en hosts...
    powershell -Command "(Get-Content '%HOSTS%') | Where-Object { $_ -notmatch 'riotgames' } | Set-Content '%HOSTS%'"
    ipconfig /flushdns >nul
    echo       OK
)

echo.
echo  ============================================
echo   Listo!
echo.
echo   El screensaver esta instalado y activo.
echo   Se activara despues de 5 minutos de inactividad.
echo.
echo   Para probarlo ahora: clic derecho en el
echo   escritorio ^> Personalizar ^> Protector de
echo   pantalla ^> Vista previa
echo  ============================================
echo.
pause
