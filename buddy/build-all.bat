@echo off
setlocal
cd /d "%~dp0"

echo Building bugtopia.dll (BepInEx)...
dotnet build buddy.csproj -c Release
if errorlevel 1 exit /b 1

echo.
echo Done.
echo   bin\BepInEx\Release\bugtopia.dll  -^> auto-deployed to BepInEx\plugins\ (when it exists)
echo   plugins\ and internal-plugins\   -^> %%USERPROFILE%%\AppData\LocalLow\Bugtopia\Plugins
echo                                        (internal-plugins is optional; .enabled is not written)