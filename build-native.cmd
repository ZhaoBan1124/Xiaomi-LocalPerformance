@echo off
setlocal
if "%~1"=="" (
  echo Pass the Visual Studio installation path, or run build.ps1.
  exit /b 2
)
call "%~1\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
pushd "%~dp0"
if not exist build mkdir build
cl /nologo /std:c++17 /EHsc /MT /O2 /LD /utf-8 /Brepro src\NativeBridge.cpp /Fo:build\NativeBridge.obj /Fe:build\NativeBridge.dll /link /Brepro /DYNAMICBASE /NXCOMPAT
set "buildResult=%errorlevel%"
popd
exit /b %buildResult%
