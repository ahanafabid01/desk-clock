@echo off
rem Builds DeskClock.exe and DeskClockSetup.exe with the C# compiler included in Windows. Nothing to install.
rem "build.cmd test" builds separately named copies in build\ instead: own settings, never touch the real clock.
setlocal
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set CSC=%FW%\csc.exe
set OPTS=/nologo /target:winexe /platform:x64 /optimize+ /highentropyva+ /warnaserror+ /win32manifest:src\app.manifest /win32icon:build\app.ico /r:System.Drawing.dll
set APP=%OPTS% /resource:src\MainWindow.xaml,MainWindow.xaml /lib:%FW%\WPF /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll
set DRAW=src\DeskClock.cs src\Drawing.cs src\Kit.cs src\Designs\*.cs
set APPSRC=%DRAW% src\MainWindow.cs src\Version.cs
set SETUPSRC=src\Setup.cs src\Version.cs
if not exist build mkdir build

"%CSC%" /nologo /define:CHECK /r:System.Drawing.dll /out:build\check.exe %DRAW% src\Check.cs || exit /b 1
build\check.exe build || exit /b 1

if "%1"=="test" (
  "%CSC%" %APP% /define:TEST /out:build\DeskClockTest.exe %APPSRC% || exit /b 1
  "%CSC%" %OPTS% /define:TEST /r:System.Windows.Forms.dll /resource:build\DeskClockTest.exe,app /out:build\DeskClockTestSetup.exe %SETUPSRC% || exit /b 1
  echo Built build\DeskClockTest.exe and build\DeskClockTestSetup.exe
  exit /b 0
)
"%CSC%" %APP% /out:build\DeskClock.new.exe %APPSRC% || exit /b 1
"%CSC%" %OPTS% /r:System.Windows.Forms.dll /resource:build\DeskClock.new.exe,app /out:DeskClockSetup.exe %SETUPSRC% || exit /b 1
rem A running exe can be renamed but not overwritten, so step it aside if a plain replace fails.
move /y build\DeskClock.new.exe DeskClock.exe >nul 2>nul && goto done
move /y DeskClock.exe build\DeskClock.old.exe >nul || (echo Exit the clock from its tray menu, then build again. & exit /b 1)
move /y build\DeskClock.new.exe DeskClock.exe >nul || exit /b 1
:done
echo Built DeskClock.exe and DeskClockSetup.exe
