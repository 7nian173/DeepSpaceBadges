@echo off
setlocal
set "ROOT=%~dp0"
set "GAME=F:\SteamLibrary\steamapps\common\Probably Stolen"
set "M=%GAME%\Probably Stolen_Data\Managed"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if not exist "%M%\Assembly-CSharp.dll" (
  echo [build] game assemblies not found: %M%
  exit /b 1
)

if not exist "%CSC%" (
  echo [build] csc not found: %CSC%
  exit /b 1
)

if not exist "%ROOT%mod" mkdir "%ROOT%mod"

echo [build] compiling...
"%CSC%" -nologo -target:library -langversion:5 -codepage:65001 -optimize ^
  -out:"%ROOT%mod\DeepSpaceBadges.dll" ^
  -r:"%M%\Assembly-CSharp.dll" ^
  -r:"%M%\0Harmony.dll" ^
  -r:"%M%\UnityEngine.CoreModule.dll" ^
  -r:"%M%\UnityEngine.UI.dll" ^
  -r:"%M%\UnityEngine.UIModule.dll" ^
  -r:"%M%\UnityEngine.TextRenderingModule.dll" ^
  -r:"%M%\Unity.TextMeshPro.dll" ^
  -r:"%M%\netstandard.dll" ^
  "%ROOT%src\*.cs"

if errorlevel 1 (
  echo [build] FAILED
  exit /b 1
)

if exist "%ROOT%dist" rmdir /s /q "%ROOT%dist"
mkdir "%ROOT%dist\DeepSpaceBadges"
copy /y "%ROOT%mod\DeepSpaceBadges.dll" "%ROOT%dist\DeepSpaceBadges\" >nul
copy /y "%ROOT%mod\manifest.xml" "%ROOT%dist\DeepSpaceBadges\" >nul
if exist "%ROOT%preview.png" copy /y "%ROOT%preview.png" "%ROOT%dist\DeepSpaceBadges\" >nul
xcopy /y /i /q "%ROOT%Localization" "%ROOT%dist\DeepSpaceBadges\Localization\" >nul

echo [build] ok: mod\DeepSpaceBadges.dll, staged in dist\DeepSpaceBadges
endlocal
