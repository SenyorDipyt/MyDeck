@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /win32icon:icon.ico /win32manifest:app.manifest /out:MyDeck.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Security.dll /resource:index.html,index.html MyDeck.cs
if errorlevel 1 exit /b 1
if not exist release mkdir release
copy /y MyDeck.exe release >nul
copy /y README.txt release >nul
copy /y THIRD-PARTY.txt release >nul
if /i "%~1"=="--no-run" exit /b 0
start "" MyDeck.exe
