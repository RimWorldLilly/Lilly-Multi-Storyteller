@echo off
setlocal
cd /d "%~dp0"
if not exist "..\..\Assembly-CSharp.dll" exit /b 1
if not exist "..\..\UnityStubs.dll" exit /b 1
if not exist "..\..\..\..\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll" exit /b 1
dotnet build "%~dp0Source\LillyMultiStoryteller.csproj" -c Release --nologo
exit /b %errorlevel%
