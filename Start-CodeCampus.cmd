@echo off
cd /d "%~dp0"
echo Apply the required EF migration first - see START_AR.md.
echo Starting CodeCampus v4.0 from %CD%
dotnet run --project "CodeCampus.API\CodeCampus.API.csproj" --launch-profile https
pause
