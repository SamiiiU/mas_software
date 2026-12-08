@echo off
REM Builds the desktop app into the "desktop" folder (needs .NET 10 SDK and Node.js).
REM Afterwards, double-click desktop\MAS_Simulator.exe
cd /d "%~dp0web"
if not exist node_modules call npm ci || goto fail
call npm run build || goto fail
xcopy /e /i /y /q out "..\src\Mas.Web\wwwroot" >nul || goto fail
cd /d "%~dp0src"
dotnet publish Mas.Web -c Release -o "%~dp0desktop" --nologo || goto fail
dotnet publish Mas.Desktop -c Release -o "%~dp0desktop" --nologo || goto fail
echo.
echo Done. Double-click desktop\MAS_Simulator.exe
pause
exit /b
:fail
echo Build failed. See the message above.
pause
