# ==============================================================================
# NextSem ThinClient: RDP Wrapper 10.0.26100.9549 Automatic Fix Script
# ==============================================================================

# 1. Require Admin Elevation
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Warning "Requesting Administrator elevation..."
    Start-Process powershell -Verb RunAs -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`""
    exit
}

Clear-Host
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "  NextSem ThinClient: Fixing RDP Wrapper for Build 10.0.26100    " -ForegroundColor Yellow
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host ""

$iniPath = "C:\Program Files\RDP Wrapper\rdpwrap.ini"

if (-not (Test-Path $iniPath)) {
    Write-Error "Could not find $iniPath! Make sure RDP Wrapper is installed."
    pause
    exit
}

# 2. Stop Remote Desktop Service
Write-Host "[1/4] Stopping Remote Desktop Service (TermService)..." -ForegroundColor Green
Stop-Service -Name "TermService" -Force -ErrorAction SilentlyContinue

# 3. Add 10.0.26100.9549 Definition Block if not already present
Write-Host "[2/4] Updating rdpwrap.ini with Build 10.0.26100.9549 offsets..." -ForegroundColor Green

$content = Get-Content -Path $iniPath -Raw
if ($content -notmatch "\[10\.0\.26100\.9549\]") {
    $patchBlock = @"


[10.0.26100.9549-SLInit]
bServerSku.x64=131314
bRemoteConnAllowed.x64=13132C
bFUSEnabled.x64=13133C
bAppServerAllowed.x64=131320
bMultimonAllowed.x64=131330
lMaxUserSessions.x64=131318
ulMaxDebugSessions.x64=131338
bInitialized.x64=131310

[10.0.26100.9549]
LocalOnlyPatch.x64=1
LocalOnlyOffset.x64=9CB81
LocalOnlyCode.x64=jmpshort
SingleUserPatch.x64=1
SingleUserOffset.x64=A96FB
SingleUserCode.x64=mov_eax_1_nop_2
DefPolicyPatch.x64=1
DefPolicyOffset.x64=A689D
DefPolicyCode.x64=CDefPolicy_Query_r9d_rdi_jmp
SLInitHook.x64=1
SLInitOffset.x64=BD8B8
SLInitFunc.x64=New_CSLQuery_Initialize

"@
    Add-Content -Path $iniPath -Value $patchBlock -Encoding ASCII
    Write-Host "  -> Successfully added 10.0.26100.9549 configuration to rdpwrap.ini!" -ForegroundColor Green
} else {
    Write-Host "  -> Build 10.0.26100.9549 is already present in rdpwrap.ini." -ForegroundColor Gray
}

# 4. Uncheck Single Session Per User in Registry (Allow multi-user)
Write-Host "[3/4] Unlocking Concurrent Multi-User Sessions..." -ForegroundColor Green
Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name "fSingleSessionPerUser" -Value 0 -Type DWord -Force
Write-Host "  -> Multi-user concurrent sessions unlocked." -ForegroundColor Gray

# 5. Restart Remote Desktop Service
Write-Host "[4/4] Restarting Remote Desktop Service..." -ForegroundColor Green
Start-Service -Name "TermService" -ErrorAction SilentlyContinue

Write-Host ""
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "   FIX APPLIED! Opening RDPConf.exe to verify green status...    " -ForegroundColor Green
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host ""

# Launch RDPConf if found
$rdpConf = Get-ChildItem -Path "C:\Program Files\RDP Wrapper", "c:\Users\Manoj\Downloads" -Filter "RDPConf.exe" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
if ($rdpConf) {
    Start-Process $rdpConf.FullName
}

if ([Environment]::UserInteractive -and -not [Console]::IsInputRedirected) {
    Write-Host "Press any key to close..." -ForegroundColor Gray
    try { $null = [Console]::ReadKey($true) } catch { }
}

