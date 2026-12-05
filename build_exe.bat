@echo off
chcp 65001 >nul
title Builder - VDJ Optimizer v1.0 (Standalone GitHub Release)
color 0C

echo ============================================================================
echo   BUILDING VDJ OPTIMIZER v1.0 (.NET 8 - STANDALONE EXECUTABLE)
echo ============================================================================
echo.

where dotnet >nul 2>nul
if %errorlevel% neq 0 (
    echo [ERROR] .NET 8 SDK was not found on this PC.
    echo Download it from: https://dotnet.microsoft.com/download/dotnet/8.0
    echo Select ".NET SDK 8.0 (x64)", install it, and run this script again.
    echo.
    pause
    exit /b 1
)

echo [1/3] Cleaning previous build output...
if exist "Build_v1.0" rmdir /s /q "Build_v1.0"

echo [2/3] Publishing single-file self-contained executable for Windows x64...
echo       (Bundles .NET 8 runtime so end users need no extra dependencies)
dotnet publish "VDJOptimizer.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o "Build_v1.0"

if %errorlevel% neq 0 (
    echo.
    echo [ERROR] Build failed. Check the compiler output above.
    pause
    exit /b 1
)

echo.
echo [3/3] Done! Your executable ready for GitHub Releases is located at:
echo       %~dp0Build_v1.0\VDJOptimizer.exe
echo.
start "" "%~dp0Build_v1.0"
pause
