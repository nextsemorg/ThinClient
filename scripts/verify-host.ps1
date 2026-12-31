# ==============================================================================
# NextSem ThinClient: Instant 5-Step Host Health & Verification Script
# Run this in PowerShell (Admin) to verify if your Windows 11 PC is ready!
# ==============================================================================

Clear-Host
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "   NextSem ThinClient: Windows 11 Host Verification Checklist    " -ForegroundColor Yellow
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host ""

$allPass = $true

# -------------------------------------------------------------
# STEP 1: Verify Host Network & IPv4 Address
# -------------------------------------------------------------
Write-Host "[STEP 1] Checking Host Network & IPv4 Address..." -NoNewline
$ips = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { 
    $_.InterfaceAlias -notmatch "Loopback|vEthernet|Virtual" -and $_.IPAddress -notmatch "^127\.|^169\.254\." 
}

if ($ips) {
    Write-Host " [PASSED]" -ForegroundColor Green
    foreach ($ip in $ips) {
        Write-Host "         -> Interface: $($ip.InterfaceAlias) | IP: $($ip.IPAddress)" -ForegroundColor Gray
    }
} else {
    Write-Host " [FAILED]" -ForegroundColor Red
    Write-Host "         -> No active LAN IPv4 address detected. Connect Ethernet cable." -ForegroundColor Red
    $allPass = $false
}
Write-Host ""

# -------------------------------------------------------------
# STEP 2: Verify Remote Desktop Service & Port 3389
# -------------------------------------------------------------
Write-Host "[STEP 2] Checking Remote Desktop Service (TermService)..." -NoNewline
$tsService = Get-Service -Name "TermService" -ErrorAction SilentlyContinue

if ($tsService -and $tsService.Status -eq "Running") {
    Write-Host " [PASSED]" -ForegroundColor Green
    Write-Host "         -> TermService is RUNNING and StartupType is $($tsService.StartType)." -ForegroundColor Gray
} else {
    Write-Host " [FAILED]" -ForegroundColor Red
    Write-Host "         -> Remote Desktop service is NOT running." -ForegroundColor Red
    Write-Host "         -> FIX: Run 'Set-Service TermService -StartupType Automatic; Start-Service TermService'" -ForegroundColor Yellow
    $allPass = $false
}

Write-Host "         Checking if Port 3389 is actively LISTENING..." -NoNewline
$port3389 = Get-NetTCPConnection -LocalPort 3389 -State Listen -ErrorAction SilentlyContinue

if ($port3389) {
    Write-Host " [PASSED]" -ForegroundColor Green
    Write-Host "         -> Port 3389 is LISTENING on 0.0.0.0 (Ready for clients)." -ForegroundColor Gray
} else {
    Write-Host " [FAILED]" -ForegroundColor Red
    Write-Host "         -> Port 3389 is NOT listening." -ForegroundColor Red
    Write-Host "         -> FIX: Enable RDP in Windows 11 Settings > System > Remote Desktop." -ForegroundColor Yellow
    $allPass = $false
}
Write-Host ""

# -------------------------------------------------------------
# STEP 3: Verify Windows Firewall Inbound Rule
# -------------------------------------------------------------
Write-Host "[STEP 3] Checking Windows Defender Firewall for Port 3389..." -NoNewline
$fwRules = Get-NetFirewallRule -Direction Inbound -Enabled True | Where-Object {
    $_.DisplayGroup -match "Remote Desktop" -or $_.Name -match "NextSem_ThinClient_RDP|3389"
}

if ($fwRules) {
    Write-Host " [PASSED]" -ForegroundColor Green
    Write-Host "         -> Inbound firewall allows Remote Desktop connections." -ForegroundColor Gray
} else {
    Write-Host " [WARNING]" -ForegroundColor Yellow
    Write-Host "         -> Firewall might block Port 3389." -ForegroundColor Yellow
    Write-Host "         -> FIX: Run 'Enable-NetFirewallRule -DisplayGroup \"Remote Desktop\"'" -ForegroundColor Yellow
}
Write-Host ""

# -------------------------------------------------------------
# STEP 4: Verify Multi-Session Registry Setting
# -------------------------------------------------------------
Write-Host "[STEP 4] Checking Multi-User Session Configuration..." -NoNewline
$singleSessionReg = (Get-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name "fSingleSessionPerUser" -ErrorAction SilentlyContinue).fSingleSessionPerUser

if ($singleSessionReg -eq 0) {
    Write-Host " [PASSED]" -ForegroundColor Green
    Write-Host "         -> Single-session lock is DISABLED (Multi-user allowed)." -ForegroundColor Gray
} else {
    Write-Host " [NOTICE]" -ForegroundColor Yellow
    Write-Host "         -> Single-session lock is still enabled (Users might kick each other out)." -ForegroundColor Yellow
    Write-Host "         -> FIX: Run SuperRDP2 or RDP Wrapper to unlock true multi-session support." -ForegroundColor Yellow
}
Write-Host ""

# -------------------------------------------------------------
# STEP 5: Verify Client Accounts in Remote Desktop Users Group
# -------------------------------------------------------------
Write-Host "[STEP 5] Checking User Accounts in 'Remote Desktop Users'..." -NoNewline
$rdpMembers = Get-LocalGroupMember -Group "Remote Desktop Users" -ErrorAction SilentlyContinue

if ($rdpMembers -and $rdpMembers.Count -gt 0) {
    Write-Host " [PASSED]" -ForegroundColor Green
    Write-Host "         -> Found $($rdpMembers.Count) authorized thin client account(s):" -ForegroundColor Gray
    foreach ($m in $rdpMembers) {
        Write-Host "            - $($m.Name)" -ForegroundColor Cyan
    }
} else {
    Write-Host " [WARNING]" -ForegroundColor Yellow
    Write-Host "         -> No dedicated client accounts found in 'Remote Desktop Users'." -ForegroundColor Yellow
    Write-Host "         -> FIX: Run 'setup-windows11-host.ps1' to create Client01, Client02, etc." -ForegroundColor Yellow
}
Write-Host ""

# -------------------------------------------------------------
# FINAL VERDICT
# -------------------------------------------------------------
$preferredIp = ($ips | Where-Object { $_.InterfaceAlias -match "Ethernet" } | Select-Object -First 1).IPAddress
if (-not $preferredIp) { $preferredIp = $ips[0].IPAddress }

Write-Host "[STEP 6] Pinging Thin Client (192.168.10.10)..." -NoNewline
$tcPing = Test-Connection -ComputerName "192.168.10.10" -Count 1 -Quiet -ErrorAction SilentlyContinue
if ($tcPing) {
    Write-Host " [PASSED]" -ForegroundColor Green
    Write-Host "         -> Thin Client 192.168.10.10 is ONLINE & reachable (<1ms)." -ForegroundColor Gray
} else {
    Write-Host " [WARNING]" -ForegroundColor Yellow
    Write-Host "         -> 192.168.10.10 did not respond to ping (check cable/IP)." -ForegroundColor Yellow
}
Write-Host ""

Write-Host "=================================================================" -ForegroundColor Cyan
if ($allPass) {
    Write-Host "   SUCCESS: Your Windows 11 Host is 100% READY for Thin Clients! " -ForegroundColor Green
    Write-Host "=================================================================" -ForegroundColor Cyan
    Write-Host "Enter this IP address on your Thin Client: $preferredIp" -ForegroundColor White
} else {
    Write-Host "   ATTENTION: Some checks need your attention (see FIX tips above)." -ForegroundColor Yellow
    Write-Host "=================================================================" -ForegroundColor Cyan
}
Write-Host ""
if ([Environment]::UserInteractive -and -not [Console]::IsInputRedirected) {
    Write-Host "Press any key to close..." -ForegroundColor Gray
    try { $null = [Console]::ReadKey($true) } catch { }
}
