# Runs the fiscal/provincial outbox worker (same config as API: in-memory or Docker SQL).
param(
    [string]$Environment = "Development"
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
$env:ASPNETCORE_ENVIRONMENT = $Environment
$profile = if ($Environment -eq "Docker") { "Docker" } else { "MedTax.Workers" }
Write-Host "Starting MedTax.Workers (ASPNETCORE_ENVIRONMENT=$Environment) — health http://localhost:5081/health"
dotnet run --project src/MedTax.Workers --launch-profile $profile
Pop-Location