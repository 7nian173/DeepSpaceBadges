@echo off
setlocal
set "ROOT=%~dp0"
set "GAME=F:\SteamLibrary\steamapps\common\Probably Stolen"
set "DEST=%GAME%\Mods\DeepSpaceBadges"

if not exist "%ROOT%dist\DeepSpaceBadges\DeepSpaceBadges.dll" (
  echo [deploy] run build.bat first
  exit /b 1
)

if exist "%DEST%" rmdir /s /q "%DEST%"
mkdir "%DEST%"
xcopy /y /q /s /e /i "%ROOT%dist\DeepSpaceBadges" "%DEST%\" >nul

echo [deploy] installed to %DEST%
endlocal
