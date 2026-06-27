@echo off
:: Ejecutar como Administrador

echo Buscando csc.exe...
echo.

for %%v in (4.0.30319 3.5 2.0.50727) do (
    if exist "%SystemRoot%\Microsoft.NET\Framework64\v%%v\csc.exe" (
        echo ENCONTRADO: %SystemRoot%\Microsoft.NET\Framework64\v%%v\csc.exe
    )
    if exist "%SystemRoot%\Microsoft.NET\Framework\v%%v\csc.exe" (
        echo ENCONTRADO: %SystemRoot%\Microsoft.NET\Framework\v%%v\csc.exe
    )
)

echo.
echo Verificando archivo .cs:
if exist "C:\Riot Games\LeagueDisplays\LeagueDisplaysNew.cs" (
    echo OK - LeagueDisplaysNew.cs existe
) else (
    echo ERROR - No se encuentra LeagueDisplaysNew.cs
)

echo.
echo Compilando...
"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe /out:"C:\Riot Games\LeagueDisplays\LeagueDisplaysNew.scr" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "C:\Riot Games\LeagueDisplays\LeagueDisplaysNew.cs"

echo.
echo Resultado compilacion: %errorLevel%
if exist "C:\Riot Games\LeagueDisplays\LeagueDisplaysNew.scr" (
    echo SCR CREADO correctamente
    echo Copiando como .exe para abrir el configurador...
    copy /Y "C:\Riot Games\LeagueDisplays\LeagueDisplaysNew.scr" "C:\Riot Games\LeagueDisplays\LeagueDisplays_Configurador.exe" >nul
    echo EXE CREADO - abre LeagueDisplays_Configurador.exe para el configurador
) else (
    echo SCR NO creado - revisa errores arriba
)

echo.
echo Registrando screensaver en el sistema...
reg add "HKCU\Control Panel\Desktop" /v SCRNSAVE.EXE /t REG_SZ /d "C:\Riot Games\LeagueDisplays\LeagueDisplaysNew.scr" /f >nul
reg add "HKCU\Control Panel\Desktop" /v ScreenSaveActive /t REG_SZ /d "1" /f >nul
reg add "HKCU\Control Panel\Desktop" /v ScreenSaveTimeOut /t REG_SZ /d "300" /f >nul
echo Screensaver registrado (activa en 5 min de inactividad)

echo.
pause
