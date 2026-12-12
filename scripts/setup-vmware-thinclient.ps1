<#
.SYNOPSIS
  Configures VMware Workstation VMs in D:\VMware_VMs (e.g., Windows 7 x64) for Thin Client RDP access via Bridged LAN.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File setup-vmware-thinclient.ps1
  powershell -ExecutionPolicy Bypass -File setup-vmware-thinclient.ps1 -VmName "Windows 7 x64" -StartHeadless
#>
param(
    [string]$VmRoot = "D:\VMware_VMs",
    [string]$VmName = "Windows 7 x64",
    [switch]$StartHeadless
)

$ErrorActionPreference = "Continue"
$vmrun = "C:\Program Files (x86)\VMware\VMware Workstation\vmrun.exe"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  NextSem ThinClient -> VMware Workstation Setup" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

if (-not (Test-Path $VmRoot)) {
    Write-Host "[ERROR] VMware folder not found at $VmRoot" -ForegroundColor Red
    exit 1
}

$vmxFiles = Get-ChildItem -Path $VmRoot -Recurse -Filter "*.vmx" -ErrorAction SilentlyContinue
if (-not $vmxFiles) {
    Write-Host "[WARN] Koi .vmx file $VmRoot me nahi mili." -ForegroundColor Yellow
    exit 0
}

Write-Host "`nAvailable VMware VMs in ${VmRoot}:" -ForegroundColor Yellow
$vmxFiles | ForEach-Object { Write-Host "  - $($_.BaseName) ($($_.FullName))" }

$target = $vmxFiles | Where-Object { $_.BaseName -ieq $VmName } | Select-Object -First 1
if (-not $target) {
    $target = $vmxFiles | Where-Object { $_.BaseName -match "win\s*7" } | Select-Object -First 1
}
if (-not $target) {
    $target = $vmxFiles | Select-Object -First 1
}

Write-Host "`nSelected VM: $($target.FullName)" -ForegroundColor Green

# Switch ethernet0.connectionType to bridged so Thin Clients on LAN can connect directly to <VM-IP>:3389
$raw = Get-Content -Path $target.FullName -Raw
if ($raw -match 'ethernet0\.connectionType\s*=\s*"[^"]*"') {
    $updated = $raw -replace 'ethernet0\.connectionType\s*=\s*"[^"]*"', 'ethernet0.connectionType = "bridged"'
} else {
    $updated = $raw + "`r`nethernet0.connectionType = `"bridged`"`r`n"
}
Set-Content -Path $target.FullName -Value $updated -Encoding Ascii -NoNewline
Write-Host "[OK] ethernet0.connectionType = `"bridged`" configured." -ForegroundColor Green

if ($StartHeadless -and (Test-Path $vmrun)) {
    Write-Host "[RUN] Starting VM in background (nogui)..." -ForegroundColor Yellow
    & $vmrun -T ws start "$($target.FullName)" nogui
    Start-Sleep -Seconds 5
    $ip = & $vmrun -T ws getGuestIPAddress "$($target.FullName)" 2>$null
    if ($ip) { Write-Host "  [OK] Guest LAN IP: $ip (Connect via ${ip}:3389)" -ForegroundColor Cyan }
}

Write-Host "`n--- Thin Client Connect Instructions ---" -ForegroundColor Magenta
Write-Host "1. VMware me '$($target.BaseName)' start karein (ya -StartHeadless flag use karein)."
Write-Host "2. Win7 ke andar Remote Desktop ON karein: sysdm.cpl -> Remote -> 'Allow connections from computers running any version of Remote Desktop'."
Write-Host "3. Win7 me password set karein aur 'ipconfig' se Win7 ka LAN IP check karein."
Write-Host "4. Thin Client (WTware / Linux / Windows) se connect karein: <Win7-LAN-IP>:3389"
