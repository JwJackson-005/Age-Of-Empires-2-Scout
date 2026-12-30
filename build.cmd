@echo off
setlocal
cd /d "%~dp0"
dotnet build Scout.sln --configuration Release || exit /b 1
dotnet run --project tests\Scout.Tests\Scout.Tests.csproj --configuration Release --no-build || exit /b 1
if /i not "%1"=="test-ui" exit /b 0
dotnet run --project tests\Scout.UiTests\Scout.UiTests.csproj --configuration Release --no-build
exit /b %errorlevel%
