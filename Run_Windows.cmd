@echo off
cd /d "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 (
  echo Install the .NET 10 SDK first, then run this file again.
  pause
  exit /b 1
)
echo Open http://localhost:5080 after the application starts.
dotnet run --project CampusBooks.csproj
pause
