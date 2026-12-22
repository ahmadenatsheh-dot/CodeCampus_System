@echo off
cd /d "%~dp0"
echo Stopping CodeCampus containers. Database volume is preserved.
docker compose down
pause
