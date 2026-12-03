# ==============================================================================
# NextSem ThinClient: Windows 11 Speed & Multi-User RDP Performance Optimizer
# Saved in: c:\Users\Manoj\nextsemorg\ThinClient\scripts\optimize-thinclient-speed.ps1
# ==============================================================================

param(
    [switch]$NoPause = $false
)

# 1. Require Administrator Elevation
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Warning "Administrator privileges required. Relaunching as Administrator..."
    $argList = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`""
    if ($NoPause) { $argList += " -NoPause" }
    Start-Process powershell -Verb RunAs -ArgumentList $argList
    exit
}

$ErrorActionPreference = "Continue"
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "   NextSem ThinClient: Windows 11 Speed & RDP Optimizer          " -ForegroundColor Yellow
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host ""

# 2. Set High Performance Power Plan & Disable Ethernet Sleep
Write-Host "[1/5] Setting High Performance Power Plan & LAN No-Sleep..." -ForegroundColor Green
try {
    powercfg /setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c 2>$null
    # Prevent NIC from sleeping on idle
    Disable-NetAdapterPowerManagement -Name "Ethernet" -ErrorAction SilentlyContinue
    Write-Host "  -> High Performance power plan & Ethernet power-save disabled." -ForegroundColor Gray
} catch {
    Write-Warning "Power plan notice: $_"
}

# 3. Optimize Terminal Services / RDP Visuals & Bandwidth
Write-Host "[2/5] Optimizing RDP Session Graphics & Compression..." -ForegroundColor Green
$tsPolicy = "HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services"
if (-not (Test-Path $tsPolicy)) { New-Item -Path $tsPolicy -Force | Out-Null }
# Disable heavy RDP wallpaper & font smoothing overhead if desired, optimize compression
Set-ItemProperty -Path $tsPolicy -Name "fEnableRemoteFXAdvancedRemoteApp" -Value 1 -Type DWord -Force
Set-ItemProperty -Path $tsPolicy -Name "fDisableWallpaper" -Value 1 -Type DWord -Force
Set-ItemProperty -Path $tsPolicy -Name "ColorDepth" -Value 4 -Type DWord -Force

$rdpTcp = "HKLM:\System\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp"
Set-ItemProperty -Path $rdpTcp -Name "fInheritColorDepth" -Value 0 -Type DWord -Force
Set-ItemProperty -Path $rdpTcp -Name "ColorDepth" -Value 4 -Type DWord -Force
Write-Host "  -> RDP wallpaper disabled & 24-bit fast color depth applied." -ForegroundColor Gray

# 4. Reduce Windows UI Animations & Transparency (Best Performance for Multi-User)
Write-Host "[3/5] Disabling UI Transparency & Heavy Animations..." -ForegroundColor Green
$personalize = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"
if (Test-Path $personalize) {
    Set-ItemProperty -Path $personalize -Name "EnableTransparency" -Value 0 -Type DWord -Force
}
$visualFx = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects"
if (-not (Test-Path $visualFx)) { New-Item -Path $visualFx -Force | Out-Null }
Set-ItemProperty -Path $visualFx -Name "VisualFXSetting" -Value 2 -Type DWord -Force

$desktop = "HKCU:\Control Panel\Desktop"
Set-ItemProperty -Path $desktop -Name "DragFullWindows" -Value "0" -Force
Set-ItemProperty -Path $desktop -Name "MenuShowDelay" -Value "50" -Force
$winMetrics = "HKCU:\Control Panel\Desktop\WindowMetrics"
Set-ItemProperty -Path $winMetrics -Name "MinAnimate" -Value "0" -Force

# Apply to Default User profile so Client01..Client05 also get fast UI
reg load HKU\TempDefault "C:\Users\Default\NTUSER.DAT" 2>$null | Out-Null
if ($LASTEXITCODE -eq 0) {
    reg add "HKU\TempDefault\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize" /v EnableTransparency /t REG_DWORD /d 0 /f | Out-Null
    reg add "HKU\TempDefault\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects" /v VisualFXSetting /t REG_DWORD /d 2 /f | Out-Null
    reg add "HKU\TempDefault\Control Panel\Desktop" /v DragFullWindows /t REG_SZ /d 0 /f | Out-Null
    reg add "HKU\TempDefault\Control Panel\Desktop" /v MenuShowDelay /t REG_SZ /d 50 /f | Out-Null
    reg add "HKU\TempDefault\Control Panel\Desktop\WindowMetrics" /v MinAnimate /t REG_SZ /d 0 /f | Out-Null
    reg unload HKU\TempDefault | Out-Null
}
Write-Host "  -> UI animations & transparency disabled for smooth multi-seat speed." -ForegroundColor Gray

# 5. Disable Heavy Background Services (Safe for Multi-Seat Host)
Write-Host "[4/5] Trimming Unnecessary Background Services (SysMain, DiagTrack)..." -ForegroundColor Green
$servicesToTrim = @("SysMain", "DiagTrack", "MapsBroker", "Fax")
foreach ($svc in $servicesToTrim) {
    $s = Get-Service -Name $svc -ErrorAction SilentlyContinue
    if ($s) {
        Stop-Service -Name $svc -Force -ErrorAction SilentlyContinue
        Set-Service -Name $svc -StartupType Disabled -ErrorAction SilentlyContinue
        Write-Host "  -> Disabled service: $svc" -ForegroundColor DarkGray
    }
}

# 6. Remove Network Throttling for Snappier LAN RDP
Write-Host "[5/5] Optimizing LAN Network Responsiveness..." -ForegroundColor Green
$mmSys = "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile"
if (Test-Path $mmSys) {
    Set-ItemProperty -Path $mmSys -Name "NetworkThrottlingIndex" -Value 0xffffffff -Type DWord -Force
    Set-ItemProperty -Path $mmSys -Name "SystemResponsiveness" -Value 10 -Type DWord -Force
}
Write-Host "  -> NetworkThrottlingIndex disabled for zero-lag LAN RDP." -ForegroundColor Gray

Write-Host ""
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "   WINDOWS 11 THIN CLIENT PERFORMANCE OPTIMIZATION COMPLETE!     " -ForegroundColor Green
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "  Tip: Reconnect Thin Client session to feel the speed boost!    " -ForegroundColor Yellow

if (-not $NoPause) {
    Write-Host ""
    Write-Host "Press any key to exit..." -ForegroundColor Gray
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
}
