@echo off
setlocal EnableExtensions DisableDelayedExpansion
cd /d "%~dp0"
if errorlevel 1 goto :error
set "PROJECT=%CD%\unity_project"
set "OUT=%PROJECT%\Builds\Android"
if not exist "%PROJECT%\ProjectSettings\ProjectVersion.txt" goto :layout
if not exist "%CD%\godot_alisios\Villas.bin" goto :layout
if not exist "%CD%\docs\licencias\Godot.txt" goto :layout
for /f "tokens=2" %%V in ('findstr /b /c:"m_EditorVersion:" "%PROJECT%\ProjectSettings\ProjectVersion.txt"') do set "VERSION=%%V"
if not defined VERSION goto :layout
if not defined CAPY_UNITY set "CAPY_UNITY=%ProgramFiles%\Unity\Hub\Editor\%VERSION%\Editor\Unity.exe"
if not exist "%CAPY_UNITY%" goto :missing
for %%D in ("%CAPY_UNITY%") do set "ANDROID=%%~dpDData\PlaybackEngines\AndroidPlayer"
if not exist "%ANDROID%\UnityEditor.Android.Extensions.dll" if not exist "%ANDROID%\SDK\platform-tools\adb.exe" goto :missing
if not exist "%OUT%" mkdir "%OUT%"
if not exist "%OUT%" goto :error
set "BUILD=%OUT%\Capy-Cubierta-%RANDOM%-%RANDOM%.apk"
set "LOG=%BUILD%.log"
if exist "%BUILD%" goto :error
echo Compilando Capy Battle. La primera importacion puede tardar varios minutos.
echo Registro de Unity "%LOG%"
start "" /wait "%CAPY_UNITY%" -batchmode -quit -projectPath "%PROJECT%" -buildTarget Android -executeMethod CapyMergeDefense.EditorTools.BuildPlaytest.Run -capyBuildOutput "%BUILD%" -logFile "%LOG%"
if errorlevel 1 goto :error
if not exist "%BUILD%" goto :error
echo APK comprobado en "%BUILD%"
set "ADB=%ANDROID%\SDK\platform-tools\adb.exe"
if not exist "%ADB%" goto :manual
"%ADB%" get-state 2>nul | findstr /x "device" >nul
if errorlevel 1 goto :manual
echo Se detecto un dispositivo Android autorizado por USB.
"%ADB%" install -r "%BUILD%"
if errorlevel 1 goto :failedinstall
"%ADB%" shell am start -n com.novvin.capybattle/com.unity3d.player.UnityPlayerActivity
if errorlevel 1 goto :manual
echo Instalacion finalizada. Abre Galeria en la cubierta y elige un personaje.
goto :done
:manual
echo Copia el APK al telefono y abrelo desde Archivos para instalar.
start "" explorer.exe /select,"%BUILD%"
goto :done
:failedinstall
echo Android rechazo la instalacion. La aplicacion anterior y sus datos se conservan.
echo Si existe un conflicto de firmas, compila con la clave original.
goto :error
:layout
echo Extrae toda la carpeta antes de iniciar la prueba.
goto :error
:missing
echo Se necesita Unity %VERSION% activado con Android Build Support, SDK, NDK y OpenJDK.
echo Si esta instalado en otra carpeta, asigna a CAPY_UNITY la ruta completa de Unity.exe.
:error
echo La prueba no se completo. Cierra este proyecto en Unity antes de reintentar.
if defined LOG echo Consulta "%LOG%"
pause
exit /b 1
:done
pause
exit /b 0
