

param(
    [string]$Action = "run"
)

$ProjectPath = "HotelBookingSystem\HotelBookingSystem.csproj"

function Clean-Project {
    Write-Host "Cleaning project..." -ForegroundColor Yellow
    dotnet clean $ProjectPath
    if (Test-Path "HotelBookingSystem\bin") { Remove-Item -Recurse -Force "HotelBookingSystem\bin" }
    if (Test-Path "HotelBookingSystem\obj") { Remove-Item -Recurse -Force "HotelBookingSystem\obj" }
}

function Build-Project {
    Write-Host "Building project..." -ForegroundColor Blue
    dotnet build $ProjectPath
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Build failed!" -ForegroundColor Red
        exit 1
    }
    Write-Host "Build successful!" -ForegroundColor Green
}

function Run-Project {
    Write-Host "Starting Hotel Booking System..." -ForegroundColor Green
    Write-Host "Application will be available at: http://localhost:5072" -ForegroundColor Cyan
    dotnet run --project $ProjectPath
}

function Watch-Project {
    Write-Host "Starting in watch mode..." -ForegroundColor Magenta
    dotnet watch run --project $ProjectPath
}

switch ($Action.ToLower()) {
    "clean" { Clean-Project }
    "build" { Build-Project }
    "run" { 
        Build-Project
        Run-Project 
    }
    "watch" {
        Build-Project
        Watch-Project
    }
    "rebuild" {
        Clean-Project
        Build-Project
        Run-Project
    }
    default {
        Build-Project
        Run-Project
    }
}
