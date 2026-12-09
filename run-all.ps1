param(
    [switch]$Phone
)

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

Write-Host "======================================================" -ForegroundColor Cyan
Write-Host " Building KARAJAK Microservices Solution (25 projects) " -ForegroundColor Cyan
Write-Host "======================================================" -ForegroundColor Cyan
dotnet build "Gateway API.slnx" --nologo -v q

Write-Host "Starting Gateway API + All 6 Microservices (Auth, Car, Payment, Message, Notification, Analysis)..." -ForegroundColor Green
if ($Phone) {
    dotnet run --no-build --project "Gateway API/Gateway API.csproj" --launch-profile phone
} else {
    dotnet run --no-build --project "Gateway API/Gateway API.csproj" --launch-profile http
}
