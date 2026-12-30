@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" goto missing
set "speech="
for /d %%d in ("%SystemRoot%\Microsoft.NET\assembly\GAC_MSIL\System.Speech\v4.0_*") do if exist "%%~fd\System.Speech.dll" set "speech=%%~fd\System.Speech.dll"
if not defined speech goto missing
set "out=%~dp0out"
if not "%~1"=="" set "out=%~f1"
if not exist "%out%" mkdir "%out%" || exit /b 1
set "compile="%fx%\csc.exe" /nologo /codepage:65001 /platform:x64 /optimize+ /debug- /warnaserror+"
set "refs=/lib:"%fx%\WPF" /r:System.Security.dll,System.Xaml.dll,WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,UIAutomationClient.dll,UIAutomationTypes.dll,System.Net.Http.dll,System.Drawing.dll,System.Web.Extensions.dll /r:"%speech%""
%compile% /target:exe /out:"%out%\MakeIcon.exe" tools\MakeIcon.cs || exit /b 1
"%out%\MakeIcon.exe" "%out%\Jixiang.ico" || exit /b 1
set "app=%refs% /win32icon:"%out%\Jixiang.ico" /resource:src\Main.xml,Main.xml /resource:src\Settings.xml,Settings.xml src\*.cs"
%compile% /target:winexe /out:"%out%\JixiangAIDesktopAssistant.exe" %app% || exit /b 1
%compile% /target:winexe /define:ENGLISH /out:"%out%\JixiangAIDesktopAssistant.en.exe" %app% || exit /b 1
copy /y LICENSE "%out%\LICENSE" >nul || exit /b 1
copy /y NOTICE.md "%out%\NOTICE.md" >nul || exit /b 1
echo Built JixiangAIDesktopAssistant.exe [zh-CN] and JixiangAIDesktopAssistant.en.exe [en]
if /i not "%~2"=="test" goto done
%compile% /target:exe /main:Jixiang.Tests /out:"%out%\Checks.exe" %app% tests\*.cs || exit /b 1
"%out%\Checks.exe" || exit /b 1
:done
popd
exit /b 0
:missing
echo Windows x64 with .NET Framework 4.8 and System.Speech is required.
exit /b 1
