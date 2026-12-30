@echo off
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%CSC%" /nologo /codepage:65001 /r:System.Web.Extensions.dll /resource:catalog.json,catalog.json Catalog.cs Match.cs Tests.cs /out:Tests.exe || exit /b 1
Tests.exe || exit /b 1
"%CSC%" /nologo /codepage:65001 /target:winexe /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:Scout.exe /resource:catalog.json,catalog.json Catalog.cs Match.cs Comparison.cs TechTree.cs TitleBar.cs /win32icon:Scout.ico /resource:Scout.ico,Scout.ico /resource:trees.json,trees.json Scout.cs
if errorlevel 1 exit /b 1
if /i not "%1"=="test-ui" exit /b 0
"%CSC%" /nologo /codepage:65001 /main:UiTests /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:UiTests.exe /resource:catalog.json,catalog.json Catalog.cs Match.cs Comparison.cs TechTree.cs TitleBar.cs /win32icon:Scout.ico /resource:Scout.ico,Scout.ico /resource:trees.json,trees.json Scout.cs UiTests.cs || exit /b 1
UiTests.exe
