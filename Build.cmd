@echo off
setlocal
pushd "%~dp0" || exit /b 1
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /r:System.Drawing.dll /r:System.Windows.Forms.dll /win32icon:GMMKStandby.ico /resource:GMMKStandby.ico,GMMKStandby.ico /out:GMMKStandby.exe GMMKStandby.cs Theme.cs
if errorlevel 1 goto failed
start "" /wait ".\GMMKStandby.exe" --test
if errorlevel 1 goto failed
echo Offline checks passed.
start "" ".\GMMKStandby.exe"
popd
exit /b 0
:failed
echo Build or offline test failed.
pause
popd
exit /b 1
