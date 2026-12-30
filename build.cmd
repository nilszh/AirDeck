@echo off
rem Baut AirDeck.exe, AirDeck-Setup.exe und AirDeck-Portable.zip mit dem Compiler, der in Windows schon enthalten ist.
rem Ergebnis im Ordner "fertig".
setlocal
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set MD=%WINDIR%\System32\WinMetadata
if not exist fertig mkdir fertig
"%FW%\csc.exe" /nologo /codepage:65001 /optimize /target:winexe /platform:x64 /out:fertig\AirDeck.exe /win32icon:setup\icon.ico /win32manifest:setup\app.manifest /res:setup\icon.ico,icon.ico /res:web\app.html,app.html /res:web\pc.html,pc.html /res:web\qr.js,qr.js /res:web\lang.js,lang.js /res:web\icon.png,icon.png /res:web\wach.mp4,wach.mp4 /r:System.IO.Compression.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Security.dll /r:"%FW%\WPF\UIAutomationClient.dll" /r:"%FW%\WPF\UIAutomationTypes.dll" /r:"%FW%\WPF\WindowsBase.dll" /r:System.Core.dll /r:Microsoft.CSharp.dll /r:"%FW%\System.Runtime.dll" /r:"%MD%\Windows.Foundation.winmd" /r:"%MD%\Windows.Media.winmd" src\*.cs || exit /b 1
"%FW%\csc.exe" /nologo /codepage:65001 /optimize /target:winexe /platform:x64 /out:fertig\AirDeck-Setup.exe /win32icon:setup\icon.ico /win32manifest:setup\app.manifest /res:fertig\AirDeck.exe,AirDeck.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll setup\Setup.cs src\Paths.cs src\Lang.cs || exit /b 1
rem Portable Version: dasselbe Programm, portable.txt daneben haelt alles im Ordner.
if exist fertig\portable rmdir /s /q fertig\portable
mkdir fertig\portable\AirDeck
copy /y fertig\AirDeck.exe fertig\portable\AirDeck >nul
copy /y setup\portable.txt fertig\portable\AirDeck >nul
if exist fertig\AirDeck-Portable.zip del fertig\AirDeck-Portable.zip
"%WINDIR%\System32\tar.exe" -a -cf fertig\AirDeck-Portable.zip -C fertig\portable AirDeck || exit /b 1
rmdir /s /q fertig\portable
exit /b 0
