# Start-ShopPOS.ps1
# Starts both POS.API and POS.Web in separate terminal windows.
# Run from the solution root: .\Start-ShopPOS.ps1

$root = $PSScriptRoot

Write-Host ""
Write-Host "╔══════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║        ShopPOS — Launcher            ║" -ForegroundColor Cyan
Write-Host "╚══════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# ── Check dev certificate ──────────────────────────────────────────────────
$certOut = dotnet dev-certs https --check --trust 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "Trusting HTTPS dev certificate..." -ForegroundColor Yellow
    dotnet dev-certs https --trust
} else {
    Write-Host "HTTPS dev certificate: OK" -ForegroundColor Green
}

# ── Start API (HTTP on port 5217) ──────────────────────────────────────────
Write-Host ""
Write-Host "Starting POS.API  ->  http://localhost:5217" -ForegroundColor Yellow
Start-Process powershell -ArgumentList `
    "-NoExit", "-Command", `
    "Set-Location '$root\src\POS.API'; dotnet run --launch-profile http"

Write-Host "Waiting 8 seconds for API to initialize..." -ForegroundColor Gray
Start-Sleep -Seconds 8

# ── Start Web (HTTP on port 5292) ──────────────────────────────────────────
Write-Host "Starting POS.Web  ->  http://localhost:5292" -ForegroundColor Yellow
Start-Process powershell -ArgumentList `
    "-NoExit", "-Command", `
    "Set-Location '$root\src\POS.Web'; dotnet run --launch-profile http"

Write-Host ""
Write-Host "══════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "  API      ->  http://localhost:5217/swagger"       -ForegroundColor White
Write-Host "  Health   ->  http://localhost:5217/health"        -ForegroundColor White
Write-Host "  Login    ->  http://localhost:5292/login"         -ForegroundColor White
Write-Host ""
Write-Host "  Admin:   admin@shoppos.com  /  Admin@123!"        -ForegroundColor Green
Write-Host "  Cashier: cashier@shoppos.com / Cashier@123!"      -ForegroundColor Green
Write-Host "══════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""
Write-Host "Close the two PowerShell windows to stop both servers." -ForegroundColor Gray
