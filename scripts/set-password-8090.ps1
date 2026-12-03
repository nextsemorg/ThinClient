1..5 | ForEach-Object {
    $u = "Client{0:D2}" -f $_
    Write-Host "Setting password 8090 for $u..." -ForegroundColor Cyan
    net user $u 8090
}
Write-Host ""
Write-Host "Done! Press any key to exit..." -ForegroundColor Green
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
