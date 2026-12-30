@echo off
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%CSC%" /nologo /r:System.Web.Extensions.dll Match.cs Tests.cs /out:Tests.exe || exit /b 1
Tests.exe || exit /b 1
"%CSC%" /nologo /target:winexe /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:Scout.exe Match.cs Scout.cs
