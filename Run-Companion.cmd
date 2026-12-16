@echo off
setlocal
set "tobDotnet=dotnet.exe"
if exist "%USERPROFILE%\.dotnet\dotnet.exe" set "tobDotnet=%USERPROFILE%\.dotnet\dotnet.exe"
if exist "%~dp0.dotnet\dotnet.exe" set "tobDotnet=%~dp0.dotnet\dotnet.exe"
set "tobProject=%~dp0src\TowersOfBabble.Desktop\TowersOfBabble.Desktop.csproj"
set "tobApp=%~dp0src\TowersOfBabble.Desktop\bin\Release\net10.0-windows\TowersOfBabble.Desktop.dll"

"%tobDotnet%" build "%tobProject%" --configuration Release --nologo --disable-build-servers -m:1 -p:UseSharedCompilation=false
if errorlevel 1 goto failed
"%tobDotnet%" "%tobApp%"
if errorlevel 1 goto failed
exit /b 0

:failed
echo.
echo The companion could not start. Check the message above and the project README.
pause
exit /b 1
