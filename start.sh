#!/usr/bin/env bash
set -e
cd "$(dirname "$0")"
command -v dotnet >/dev/null || { echo ".NET 8 SDK required: https://dotnet.microsoft.com/download"; exit 1; }
command -v node >/dev/null || { echo "Node.js required: https://nodejs.org"; exit 1; }
(cd src/API && ASPNETCORE_ENVIRONMENT=Development dotnet run --urls http://localhost:5000 &)
sleep 10
cd frontend && [ -d node_modules ] || npm install
npm run dev
