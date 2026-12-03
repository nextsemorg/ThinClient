# ==============================================================================
# NextSem ThinClient Automation Script for Windows 11 Host
# Purpose: Automatically configure Windows 11 as a multi-user Thin Client Host
# Author: NextSem Ecosystem
# ==============================================================================

param(
    [int]$NumberOfClients = 5,
    [string]$UsernamePrefix = "Client",
    [string]$DefaultPassword = "User@ThinClient123",
    [switch]$SkipUserCreation = $false
)

# 1. Require Administrator Elevation
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Warning "This script requires Administrator privileges. Restarting in elevated mode..."
    Start-Process powershell -Verb RunAs -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`""
    exit
}

Clear-Host
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "    NextSem ThinClient: Windows 11 Host Auto-Configurator " -ForegroundColor Yellow
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host ""

# 2. Enable Remote Desktop Service (RDP)
Write-Host "[1/5] Enabling Windows 11 Remote Desktop (RDP)..." -ForegroundColor Green
try {
    # Registry enable
    Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name "fDenyTSConnections" -Value 0
    # Enable Network Level Authentication (NLA)
    Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name "UserAuthentication" -Value 1
    # Ensure TermService is set to Automatic and running
    Set-Service -Name "TermService" -StartupType Automatic
    Start-Service -Name "TermService" -ErrorAction SilentlyContinue
    Write-Host "  -> Remote Desktop Service is now ENABLED." -ForegroundColor Gray
} catch {
    Write-Error "Failed to enable Remote Desktop: $_"
}

# 3. Configure Windows Defender Firewall for RDP (Port 3389)
Write-Host "[2/5] Configuring Windows Firewall Rules (Port 3389)..." -ForegroundColor Green
try {
    Enable-NetFirewallRule -DisplayGroup "Remote Desktop" -ErrorAction SilentlyContinue
    
    # Custom rule for TCP 3389 inbound
    $ruleName = "NextSem_ThinClient_RDP_Inbound"
    $existing = Get-NetFirewallRule -Name $ruleName -ErrorAction SilentlyContinue
    if (-not $existing) {
        New-NetFirewallRule -Name $ruleName -DisplayName "NextSem ThinClient RDP (TCP 3389)" `
            -Direction Inbound -Protocol TCP -LocalPort 3389 -Action Allow -Profile Any | Out-Null
    }
    Write-Host "  -> Firewall rules verified. Port 3389 is OPEN." -ForegroundColor Gray
} catch {
    Write-Warning "Firewall rule check had a minor notice: $_"
}

# 4. Remove Single Session Restriction (Allow multiple concurrent user sessions)
Write-Host "[3/5] Adjusting Multi-Session Policy..." -ForegroundColor Green
try {
    $tsPolicyPath = "HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services"
    if (-not (Test-Path $tsPolicyPath)) {
        New-Item -Path $tsPolicyPath -Force | Out-Null
    }
    # fSingleSessionPerUser = 0 (allow multiple sessions)
    Set-ItemProperty -Path $tsPolicyPath -Name "fSingleSessionPerUser" -Value 0 -Type DWord -Force
    Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name "fSingleSessionPerUser" -Value 0 -Type DWord -Force
    Write-Host "  -> Single session lock relaxed." -ForegroundColor Gray
    Write-Host "     (NOTE: For simultaneous concurrent desktop logins on standard Windows 11, install SuperRDP2 or RDP Wrapper)." -ForegroundColor Yellow
} catch {
    Write-Warning "Could not update single session policy: $_"
}

# 5. Create Local User Accounts for Thin Clients
if (-not $SkipUserCreation) {
    Write-Host "[4/5] Creating $NumberOfClients Thin Client user accounts..." -ForegroundColor Green
    
    # Ensure Remote Desktop Users group exists
    $rdpGroup = "Remote Desktop Users"
    
    for ($i = 1; $i -le $NumberOfClients; $i++) {
        $username = "{0}{1:D2}" -f $UsernamePrefix, $i
        
        $userExists = Get-LocalUser -Name $username -ErrorAction SilentlyContinue
        if ($null -eq $userExists) {
            $secPassword = ConvertTo-SecureString $DefaultPassword -AsPlainText -Force
            New-LocalUser -Name $username -Password $secPassword -FullName "Thin Client User $i" `
                -Description "Automated account for NextSem Thin Client" -PasswordNeverExpires | Out-Null
            Write-Host "  -> Created User: $username (Password: $DefaultPassword)" -ForegroundColor Gray
        } else {
            Write-Host "  -> User $username already exists (Skipped creation)." -ForegroundColor DarkGray
        }

        # Add to Remote Desktop Users
        try {
            Add-LocalGroupMember -Group $rdpGroup -Member $username -ErrorAction SilentlyContinue
        } catch {
            # Ignored if already member
        }
    }
    Write-Host "  -> All client accounts added to '$rdpGroup'." -ForegroundColor Gray
} else {
    Write-Host "[4/5] User creation skipped by parameter." -ForegroundColor Gray
}

# 6. Display Host Network Information for Clients
Write-Host "[5/5] Fetching Host Network Information..." -ForegroundColor Green
$ipAddresses = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { 
    $_.InterfaceAlias -notmatch "Loopback|vEthernet|Virtual" -and $_.IPAddress -notmatch "^127\.|^169\.254\." 
}

Write-Host ""
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "        WINDOWS 11 HOST CONFIGURATION COMPLETE!           " -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Enter one of these IP addresses in your Thin Client settings:" -ForegroundColor Yellow
foreach ($ip in $ipAddresses) {
    Write-Host ("  -> Interface: {0,-20} IP Address: {1}" -f $ip.InterfaceAlias, $ip.IPAddress) -ForegroundColor White
}
Write-Host ""
Write-Host "Default Login Credentials for Thin Clients:" -ForegroundColor Cyan
Write-Host ("  Username Format : {0}01, {0}02, ... up to {0}{1:D2}" -f $UsernamePrefix, $NumberOfClients) -ForegroundColor White
Write-Host ("  Password        : {0}" -f $DefaultPassword) -ForegroundColor White
Write-Host ""
Write-Host "Press any key to exit..." -ForegroundColor Gray
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

