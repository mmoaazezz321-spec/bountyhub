@echo off
chcp 65001 >nul
echo ============================================
echo   BountyHub - Starting backend + frontend
echo ============================================
where dotnet >nul 2>nul || (echo [!] .NET SDK not found. Install .NET 8 SDK from https://dotnet.microsoft.com/download & pause & exit /b 1)
where node >nul 2>nul || (echo [!] Node.js not found. Install from https://nodejs.org & pause & exit /b 1)
start "BountyHub API" cmd /k "cd /d %~dp0src\API && set ASPNETCORE_ENVIRONMENT=Development && dotnet run --urls http://localhost:5000"
echo Waiting for API to start...
timeout /t 12 >nul
cd /d %~dp0frontend
if not exist node_modules call npm install
start "" http://localhost:5173
call npm run dev
