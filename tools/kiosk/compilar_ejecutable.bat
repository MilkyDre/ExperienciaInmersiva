@echo off
setlocal
title Compilar Centro de Innovacion
cd /d "%~dp0..\.."
set "PROY=%CD%"
set "UNITY=%ProgramFiles%\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe"
if not "%~1"=="" set "UNITY=%~1"
if not exist "%UNITY%" (
  echo No encontre Unity 6000.7.0f1 en:
  echo   "%UNITY%"
  echo Arrastra tu Unity.exe sobre este archivo para usar otra ubicacion.
  pause & exit /b 1
)
if not exist "%PROY%\Assets\_Project\Scenes\Centro_Planos.unity" (
  echo Falta la escena Centro_Planos. Baja primero la rama nueva del proyecto.
  pause & exit /b 1
)
echo Cierra Unity antes de seguir.
pause
if not exist "%PROY%\Builds" mkdir "%PROY%\Builds"
echo Horneando la luz y compilando. Puede tardar bastante la primera vez; no cierres esta ventana.
"%UNITY%" -batchmode -projectPath "%PROY%" -buildTarget Win64 -executeMethod CentroInnovacion.Editor.PolishBuilder.BuildFromCommandLine -logFile "%PROY%\Builds\compilacion.log"
if errorlevel 1 (
  echo.
  echo No se pudo compilar. Manda este archivo para revisarlo:
  echo   "%PROY%\Builds\compilacion.log"
  pause & exit /b 1
)
(echo @start "" "%%~dp0CentroInnovacion.exe" -screen-width 1920 -screen-height 1080 -screen-fullscreen 1)> "%PROY%\Builds\CentroInnovacion\Abrir_rapido_1080p.bat"
echo Creando el ZIP...
powershell -NoProfile -Command "Compress-Archive -Path '%PROY%\Builds\CentroInnovacion\*' -DestinationPath '%PROY%\Builds\CentroInnovacion.zip' -Force"
echo.
echo LISTO: "%PROY%\Builds\CentroInnovacion\CentroInnovacion.exe"
explorer "%PROY%\Builds"
pause
