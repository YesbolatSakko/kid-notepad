@echo off
rem Builds KidNotepad.exe using the C# compiler that comes with Windows (.NET Framework 4.8).
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe

"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:KidNotepad.exe /win32icon:assets\bear.ico ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /resource:assets\fonts\NunitoKidText.ttf,KidNotepad.NunitoKidText.ttf ^
  /resource:assets\fonts\NunitoKidUI.ttf,KidNotepad.NunitoKidUI.ttf ^
  src\*.cs
if errorlevel 1 (
  echo.
  echo BUILD FAILED
  exit /b 1
)
echo.
echo Built KidNotepad.exe
