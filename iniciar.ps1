# Inicia la API y el front en dos ventanas de PowerShell.
$ErrorActionPreference = 'Stop'
$raiz = $PSScriptRoot

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'No se encontró .NET SDK 8. Instálalo desde https://dotnet.microsoft.com/download' }
if (-not (Get-Command npm -ErrorAction SilentlyContinue)) { throw 'No se encontró Node.js. Instálalo desde https://nodejs.org' }

if (-not (Test-Path "$raiz\frontend\node_modules")) {
    Write-Host 'Instalando dependencias del front (solo la primera vez)...' -ForegroundColor Cyan
    Push-Location "$raiz\frontend"
    npm install
    Pop-Location
}

Start-Process powershell -ArgumentList '-NoExit', '-Command', "cd '$raiz'; dotnet run --project src/GestionOperativa.Api --launch-profile http"
Start-Process powershell -ArgumentList '-NoExit', '-Command', "cd '$raiz\frontend'; npm start"

Write-Host ''
Write-Host 'API:     http://localhost:5065/swagger' -ForegroundColor Green
Write-Host 'Front:   http://localhost:4200  (se abre solo cuando compila)' -ForegroundColor Green
Write-Host 'Login:   admin@gestion.com / Admin123*' -ForegroundColor Yellow
