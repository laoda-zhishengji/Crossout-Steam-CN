@echo off
setlocal
chcp 65001 >nul

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.x x64 compiler not found: %CSC%
    exit /b 1
)

if not exist "%~dp0dist" mkdir "%~dp0dist"

echo Compiling CrossoutSteamCN.exe ...
"%CSC%" /nologo /codepage:65001 /utf8output /target:winexe /platform:x64 /optimize+ ^
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
    /out:"%~dp0dist\CrossoutSteamCN.exe" ^
    "%~dp0src\Tgp2Archive.cs" ^
    "%~dp0src\StringMerger.cs" ^
    "%~dp0src\PatchEngine.cs" ^
    "%~dp0src\MainForm.cs" ^
    "%~dp0src\Program.cs"

if errorlevel 1 (
    echo [ERROR] Compilation failed.
    exit /b 1
)

for %%I in ("%~dp0dist\CrossoutSteamCN.exe") do echo [OK] Output: %%~fI (%%~zI bytes)
echo === SHA256 ===
certutil -hashfile "%~dp0dist\CrossoutSteamCN.exe" SHA256
endlocal
