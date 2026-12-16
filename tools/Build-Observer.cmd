@echo off
setlocal
if "%~1"=="" exit /b 2
call "%~1\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
pushd "%~dp0.."
if not exist artifacts mkdir artifacts
cl /nologo /std:c++17 /EHsc /W4 /utf-8 /MT /O2 /Brepro tools\Observe-Paths.cpp /Fo:artifacts\LP-Path-Observer.obj /Fe:artifacts\LP-Path-Observer.exe /link /Brepro /DYNAMICBASE /NXCOMPAT
set "rc=%errorlevel%"
popd
exit /b %rc%
