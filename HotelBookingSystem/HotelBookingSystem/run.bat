@echo off
echo ===========================================
echo    Hotel Booking System - Quick Build/Run
echo ===========================================

if "%1"=="clean" goto clean
if "%1"=="build" goto build
if "%1"=="run" goto run
if "%1"=="watch" goto watch

:run
echo Building project...
dotnet build HotelBookingSystem/HotelBookingSystem.csproj
if errorlevel 1 (
    echo Build failed!
    pause
    exit /b 1
)
echo Build successful!
echo.
echo Starting application...
echo Application will be available at: http://localhost:5072
dotnet run --project HotelBookingSystem/HotelBookingSystem.csproj
goto end

:build
echo Building project...
dotnet build HotelBookingSystem/HotelBookingSystem.csproj
goto end

:clean
echo Cleaning project...
dotnet clean HotelBookingSystem/HotelBookingSystem.csproj
rmdir /s /q HotelBookingSystem\bin 2>nul
rmdir /s /q HotelBookingSystem\obj 2>nul
echo Clean completed!
goto end

:watch
echo Starting in watch mode...
dotnet watch run --project HotelBookingSystem/HotelBookingSystem.csproj
goto end

:end
echo.
echo Usage: run.bat [clean|build|run|watch]
echo   clean - Clean the project
echo   build - Build the project only
echo   run   - Build and run the project (default)
echo   watch - Run in watch mode (auto-reload)
