@echo off
REM ============================================================
REM  Queuing Model Simulator - graphical version
REM
REM  Just double-click this file.
REM  If QueuingSimulator.exe will not start, this script rebuilds
REM  it from the source files using the C# compiler that is
REM  already inside Windows.
REM ============================================================
title Queuing Model Simulator
cd /d "%~dp0"

if exist "%~dp0QueuingSimulator.exe" (
    start "" "%~dp0QueuingSimulator.exe"
    exit /b
)

cls
echo ==========================================================
echo   QUEUING MODEL SIMULATOR
echo ==========================================================
echo.
echo The program was not found, so it will be rebuilt.
echo.

set CSC=
if exist "%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not defined CSC if exist "%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe

if not defined CSC goto nodotnet

set WPF=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF
if not exist "%WPF%\PresentationFramework.dll" set WPF=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\WPF

echo Compiler : %CSC%
echo Building ...
"%CSC%" /nologo /target:winexe /out:"%~dp0QueuingSimulator.exe" ^
  /r:"%WPF%\PresentationFramework.dll" ^
  /r:"%WPF%\PresentationCore.dll" ^
  /r:"%WPF%\WindowsBase.dll" ^
  /r:System.Xaml.dll ^
  "%~dp0gui\QueuingEngine.cs" "%~dp0gui\MainWindow.cs"

if errorlevel 1 goto buildfail

echo Build successful.
start "" "%~dp0QueuingSimulator.exe"
exit /b

:nodotnet
echo ==========================================================
echo   PROBLEM: .NET Framework was not found on this PC
echo ==========================================================
echo.
echo This program needs the Microsoft .NET Framework, which is
echo normally already installed on Windows 8, 10 and 11.
echo.
echo HOW TO FIX IT:
echo   1. Press the Windows key and type:  Windows Features
echo   2. Open "Turn Windows features on or off"
echo   3. Tick ".NET Framework 3.5" and ".NET Framework 4.x"
echo   4. Click OK and restart the PC
echo.
pause
exit /b

:buildfail
echo.
echo The build failed. Please open the gui folder in Visual Studio
echo and run the project from there instead.
echo.
pause
