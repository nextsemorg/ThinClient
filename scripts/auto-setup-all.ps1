# ==============================================================================
# NextSem ThinClient: Complete One-Click Auto-Setup (Network + RDP + Users)
# Saved in: c:\Users\Manoj\nextsemorg\ThinClient\scripts\auto-setup-all.ps1
# ==============================================================================

param(
    [string]$AdapterName = "Ethernet",
    [string]$StaticIP = "192.168.10.1",
    [int]$PrefixLength = 24,
    [string]$Gateway = "",
    [string]$DnsServer = "",
    [int]$NumberOfClients = 5,
    [string]$UsernamePrefix = "Client",
    [string]$DefaultPassword = "8090",
    [switch]$SkipNetwork = $false,
    [switch]$SkipUserCreation = $false,
    [switch]$NoPause = $false
)

# 1. Require Administrator Elevation
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Warning "Administrator privileges required. Relaunching as Administrator..."
    $argList = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -AdapterName `"$AdapterName`" -StaticIP `"$StaticIP`" -PrefixLength $PrefixLength -NumberOfClients $NumberOfClients -UsernamePrefix `"$UsernamePrefix`" -DefaultPassword `"$DefaultPassword`""
    if ($Gateway) { $argList += " -Gateway `"$Gateway`"" }
    if ($DnsServer) { $argList += " -DnsServer `"$DnsServer`"" }
    if ($SkipNetwork) { $argList += " -SkipNetwork" }
    if ($SkipUserCreation) { $argList += " -SkipUserCreation" }
    if ($NoPause) { $argList += " -NoPause" }
    Start-Process powershell -Verb RunAs -ArgumentList $argList
    exit
}

$ErrorActionPreference = "Continue"
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "   NextSem ThinClient: Full Automatic Host & Network Setup       " -ForegroundColor Yellow
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host ""

# 2. Configure Static IP & Private Network Profile on Target Adapter
if (-not $SkipNetwork) {
    Write-Host "[1/6] Configuring Static IP on '$AdapterName'..." -ForegroundColor Green
    $adapter = Get-NetAdapter -Name $AdapterName -ErrorAction SilentlyContinue
    if ($null -eq $adapter) {
        Write-Warning "Adapter '$AdapterName' not found. Available physical adapters:"
        Get-NetAdapter | Where-Object { $_.Virtual -eq $false } | Format-Table Name, Status, MacAddress -AutoSize
    } else {
        # Set Network Profile to Private (if connected)
        try {
            Set-NetConnectionProfile -InterfaceAlias $AdapterName -NetworkCategory Private -ErrorAction SilentlyContinue
            Write-Host "  -> Network profile set to Private." -ForegroundColor Gray
        } catch {}

        # Remove existing IPv4 addresses on this adapter to avoid duplicates/APIPA
        $existingIPs = Get-NetIPAddress -InterfaceAlias $AdapterName -AddressFamily IPv4 -ErrorAction SilentlyContinue
        foreach ($ip in $existingIPs) {
            if ($ip.IPAddress -ne $StaticIP) {
                Remove-NetIPAddress -InterfaceAlias $AdapterName -IPAddress $ip.IPAddress -Confirm:$false -ErrorAction SilentlyContinue
            }
        }

        # Remove old default routes on this adapter if Gateway is not used (keeps WiFi internet intact)
        if (-not $Gateway) {
            Remove-NetRoute -InterfaceAlias $AdapterName -DestinationPrefix "0.0.0.0/0" -Confirm:$false -ErrorAction SilentlyContinue
        }

        # Assign Static IP if not already set
        $alreadySet = Get-NetIPAddress -InterfaceAlias $AdapterName -AddressFamily IPv4 -ErrorAction SilentlyContinue | Where-Object { $_.IPAddress -eq $StaticIP }
        if (-not $alreadySet) {
            $ipParams = @{
                InterfaceAlias = $AdapterName
                IPAddress      = $StaticIP
                PrefixLength   = $PrefixLength
                ErrorAction    = "Stop"
            }
            if ($Gateway) { $ipParams["DefaultGateway"] = $Gateway }
            New-NetIPAddress @ipParams | Out-Null
            Write-Host "  -> Static IP assigned: $StaticIP/$PrefixLength" -ForegroundColor Cyan
        } else {
            Write-Host "  -> Static IP already set: $StaticIP/$PrefixLength" -ForegroundColor Gray
        }

        if ($DnsServer) {
            Set-DnsClientServerAddress -InterfaceAlias $AdapterName -ServerAddresses $DnsServer -ErrorAction SilentlyContinue
            Write-Host "  -> DNS set to: $DnsServer" -ForegroundColor Gray
        }
    }
} else {
    Write-Host "[1/6] Network configuration skipped." -ForegroundColor DarkGray
}

# 3. Enable Remote Desktop (RDP) + NLA + TermService
Write-Host "[2/6] Enabling Remote Desktop Service (RDP + NLA)..." -ForegroundColor Green
Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name "fDenyTSConnections" -Value 0 -Type DWord -Force
Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name "UserAuthentication" -Value 1 -Type DWord -Force
Set-Service -Name "TermService" -StartupType Automatic
Start-Service -Name "TermService" -ErrorAction SilentlyContinue
Write-Host "  -> RDP & TermService enabled and running." -ForegroundColor Gray

# 4. Configure Windows Defender Firewall (Port 3389)
Write-Host "[3/6] Configuring Windows Firewall (TCP 3389)..." -ForegroundColor Green
Enable-NetFirewallRule -DisplayGroup "Remote Desktop" -ErrorAction SilentlyContinue
$ruleName = "NextSem_ThinClient_RDP_Inbound"
if (-not (Get-NetFirewallRule -Name $ruleName -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -Name $ruleName -DisplayName "NextSem ThinClient RDP (TCP 3389)" `
        -Direction Inbound -Protocol TCP -LocalPort 3389 -Action Allow -Profile Any | Out-Null
}
Write-Host "  -> Firewall rule verified (TCP 3389 OPEN)." -ForegroundColor Gray

# 5. Multi-Session Policy & Anti-Kickout Settings
Write-Host "[4/6] Applying Multi-Session & Anti-Kickout Policies..." -ForegroundColor Green
$tsPolicyPath = "HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services"
if (-not (Test-Path $tsPolicyPath)) { New-Item -Path $tsPolicyPath -Force | Out-Null }
Set-ItemProperty -Path $tsPolicyPath -Name "fSingleSessionPerUser" -Value 0 -Type DWord -Force
Set-ItemProperty -Path $tsPolicyPath -Name "MaxInstanceCount" -Value 999999 -Type DWord -Force
Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name "fSingleSessionPerUser" -Value 0 -Type DWord -Force
Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name "MaxIdleTime" -Value 0 -Type DWord -Force
Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name "MaxDisconnectionTime" -Value 0 -Type DWord -Force
Write-Host "  -> Multi-session & idle/disconnect policies updated." -ForegroundColor Gray

# Run TermsrvPatcher if present in scripts folder so Windows 11 allows concurrent logins
$patcher = Join-Path $PSScriptRoot "TermsrvPatcher.ps1"
if (Test-Path $patcher) {
    Write-Host "  -> Running TermsrvPatcher.ps1 for concurrent multi-user sessions..." -ForegroundColor Yellow
    try {
        & $patcher -ErrorAction SilentlyContinue
    } catch {
        Write-Warning "TermsrvPatcher notice: $_"
    }
}

# 6. Create Thin Client User Accounts
if (-not $SkipUserCreation) {
    Write-Host "[5/6] Ensuring $NumberOfClients Thin Client user accounts..." -ForegroundColor Green
    $rdpGroup = "Remote Desktop Users"
    for ($i = 1; $i -le $NumberOfClients; $i++) {
        $username = "{0}{1:D2}" -f $UsernamePrefix, $i
        $secPassword = ConvertTo-SecureString $DefaultPassword -AsPlainText -Force
        if ($null -eq (Get-LocalUser -Name $username -ErrorAction SilentlyContinue)) {
            New-LocalUser -Name $username -Password $secPassword -FullName "Thin Client User $i" `
                -Description "NextSem ThinClient Automated Account" -PasswordNeverExpires | Out-Null
            Write-Host "  -> Created User: $username" -ForegroundColor Gray
        } else {
            Set-LocalUser -Name $username -Password $secPassword -ErrorAction SilentlyContinue
            Write-Host "  -> User $username already exists (Password synced)." -ForegroundColor DarkGray
        }
        Add-LocalGroupMember -Group $rdpGroup -Member $username -ErrorAction SilentlyContinue
    }
} else {
    Write-Host "[5/6] User creation skipped." -ForegroundColor DarkGray
}

# 7. Verify RDP Listener on Port 3389
Write-Host "[6/6] Verifying RDP Port 3389 Listener..." -ForegroundColor Green
$listener = Get-NetTCPConnection -LocalPort 3389 -State Listen -ErrorAction SilentlyContinue
if ($listener) {
    Write-Host "  -> SUCCESS: Port 3389 is LISTENING." -ForegroundColor Green
} else {
    Write-Warning "Port 3389 is not listening yet. Restart TermService or reboot PC once."
}

Write-Host ""
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "   ALL DONE! THIN CLIENT HOST IS READY                           " -ForegroundColor Green
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "  Host Adapter        : $AdapterName" -ForegroundColor White
Write-Host "  Host Server IP      : $StaticIP" -ForegroundColor Yellow
Write-Host "  Subnet Mask         : 255.255.255.0" -ForegroundColor White
Write-Host "  Thin Client IP Pool : 192.168.10.2 to 192.168.10.50 (Static on clients)" -ForegroundColor Cyan
Write-Host "  Client Logins       : ${UsernamePrefix}01 .. ${UsernamePrefix}$("{0:D2}" -f $NumberOfClients)" -ForegroundColor White
Write-Host "  Default Password    : $DefaultPassword" -ForegroundColor White
Write-Host "=================================================================" -ForegroundColor Cyan

if (-not $NoPause) {
    Write-Host ""
    Write-Host "Press any key to exit..." -ForegroundColor Gray
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
}
