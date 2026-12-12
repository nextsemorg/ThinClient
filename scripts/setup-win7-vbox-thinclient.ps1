<#
.SYNOPSIS
  Configures a Windows 7 VirtualBox VM for Thin Client RDP connections (NAT Port-Forward or Bridged LAN).
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File setup-win7-vbox-thinclient.ps1 -VmName "Win7" -Mode NAT -HostPort 3390
  powershell -ExecutionPolicy Bypass -File setup-win7-vbox-thinclient.ps1 -VmName "Win7" -Mode Bridged
#>
param(
    [string]$VmName = "",
    [ValidateSet("NAT", "Bridged")]
    [string]$Mode = "NAT",
    [int]$HostPort = 3390
)

$ErrorActionPreference = "Continue"
$vbox = "C:\Program Files\Oracle\VirtualBox\VBoxManage.exe"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  NextSem ThinClient -> Windows 7 VirtualBox Setup" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

if (-not (Test-Path $vbox)) {
    Write-Host "[ERROR] VBoxManage.exe not found at $vbox" -ForegroundColor Red
    exit 1
}

$vmsRaw = & $vbox list vms
$accessible = @()
foreach ($line in $vmsRaw) {
    if ($line -match '^"(.+)"\s+\{([^}]+)\}$' -and $Matches[1] -ne "<inaccessible>") {
        $accessible += [PSCustomObject]@{ Name = $Matches[1]; UUID = $Matches[2] }
    }
}

if ($accessible.Count -eq 0) {
    Write-Host "[WARN] Koi accessible VirtualBox VM nahi mili!" -ForegroundColor Yellow
    Write-Host "       VirtualBox Manager me pehle Windows 7 VM create/add karein, fir ye script chalayein." -ForegroundColor White
    exit 0
}

$target = $null
if ($VmName) {
    $target = $accessible | Where-Object { $_.Name -ieq $VmName } | Select-Object -First 1
} else {
    $target = $accessible | Where-Object { $_.Name -match "win\s*7|windows\s*7" } | Select-Object -First 1
    if (-not $target) { $target = $accessible | Select-Object -First 1 }
}

if (-not $target) {
    Write-Host "[ERROR] VM '$VmName' nahi mili. Available VMs:" -ForegroundColor Red
    $accessible | Format-Table -AutoSize
    exit 1
}

Write-Host "`nSelected VM: $($target.Name) ($($target.UUID))" -ForegroundColor Green

if ($Mode -eq "NAT") {
    Write-Host "[1/2] Configuring NAT Port Forwarding ($HostPort -> Guest 3389)..." -ForegroundColor Yellow
    & $vbox modifyvm $target.UUID --nic1 nat 2>$null
    & $vbox modifyvm $target.UUID --natpf1 delete "thinclient-win7-rdp" 2>$null | Out-Null
    & $vbox modifyvm $target.UUID --natpf1 "thinclient-win7-rdp,tcp,,$HostPort,,3389" 2>$null

    Write-Host "[2/2] Opening Windows Firewall TCP Port $HostPort..." -ForegroundColor Yellow
    try {
        $ruleName = "NextSem ThinClient Win7 VM ($HostPort)"
        if (Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue) {
            Remove-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue
        }
        New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $HostPort -Action Allow -Profile Private,Domain,Public | Out-Null
        Write-Host "  [OK] Firewall rule created for TCP $HostPort." -ForegroundColor Green
    } catch {
        Write-Host "  [WARN] Firewall rule add karne ke liye script ko Administrator me chalayein." -ForegroundColor DarkYellow
    }

    $hostIp = (Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.InterfaceAlias -notmatch "Loopback|VirtualBox|VMware|vEthernet" -and $_.IPAddress -notlike "169.254.*" } | Select-Object -First 1).IPAddress
    Write-Host "`nThin Client se connect karne ka address: ${hostIp}:${HostPort}" -ForegroundColor Cyan
} else {
    Write-Host "[1/1] Switching NIC1 to Bridged Adapter..." -ForegroundColor Yellow
    $activeAdapter = (Get-NetAdapter | Where-Object { $_.Status -eq "Up" -and $_.InterfaceDescription -notmatch "VirtualBox|Loopback|VMware" } | Select-Object -First 1).InterfaceDescription
    if ($activeAdapter) {
        & $vbox modifyvm $target.UUID --nic1 bridged --bridgeadapter1 "$activeAdapter" 2>$null
        Write-Host "  [OK] Bridged to: $activeAdapter" -ForegroundColor Green
        Write-Host "`nWin7 VM start karke 'ipconfig' se uska LAN IP dekhein, aur Thin Client se <Win7-IP>:3389 pe connect karein." -ForegroundColor Cyan
    } else {
        Write-Host "  [WARN] Active LAN/Wi-Fi adapter auto-detect nahi hua. VirtualBox Settings -> Network -> Bridged manually select karein." -ForegroundColor Yellow
    }
}

Write-Host "`n--- Windows 7 Guest ke andar 3 Zaroori Steps ---" -ForegroundColor Magenta
Write-Host "1. Win7 me Start -> Computer (Right Click) -> Properties -> Remote settings"
Write-Host "2. Select: 'Allow connections from computers running any version of Remote Desktop (less secure)'"
Write-Host "   (Note: Win7 Ultimate/Pro/Enterprise me built-in RDP hota hai; Home edition me RDP Wrapper chahiye)"
Write-Host "3. Win7 user account me Password set karein (blank password pe RDP block hota hai)."
