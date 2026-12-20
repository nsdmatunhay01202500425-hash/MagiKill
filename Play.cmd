@echo off
setlocal
cd /d "%~dp0"
set "engine=%USERPROFILE%\Godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64.exe"
if not exist "%engine%" (
    echo Use play.ps1 -Godot with the full path to Godot 4.5.1 .NET.
    pause
    exit /b 1
)
if not exist "assets\models\player_assassin_rigged.glb" (
    echo Extract the full roster bundle into assets first.
    pause
    exit /b 1
)
for %%S in (gold_spear egyptian_spear stone_sword demon_sword) do if not exist "assets\models\%%S.glb" (
    echo Missing %%S.glb. Extract the complete game ZIP.
    pause
    exit /b 1
)
if not exist ".godot\offline" mkdir ".godot\offline"
for %%G in ("%engine%") do copy /Y "%%~dpGGodotSharp\Tools\nupkgs\*.nupkg" ".godot\offline\" >nul
if errorlevel 1 goto fail
dotnet build
if errorlevel 1 goto fail
start "MagiKill" "%engine%" --path . --windowed --resolution 1280x720 --position 40,40 %*
exit /b 0
:fail
echo Check the GodotSharp folder and .NET 8 SDK.
pause
exit /b 1
