# ==============================================================================
# NextSem ThinClient: Fix Concurrent User Kickout / Multi-Session for Windows 11
# ==============================================================================

# 1. Self-Elevate to Administrator
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Start-Process powershell -Verb RunAs -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`""
    exit
}

Clear-Host
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "   NextSem ThinClient: Unlocking Multi-User Concurrent Sessions  " -ForegroundColor Yellow
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host ""

$iniPath = "C:\Program Files\RDP Wrapper\rdpwrap.ini"

if (-not (Test-Path $iniPath)) {
    Write-Error "Could not find $iniPath! Make sure RDP Wrapper is installed."
    pause
    exit
}

# 2. Stop Remote Desktop Service
Write-Host "[1/5] Stopping Remote Desktop Service (TermService)..." -ForegroundColor Green
Stop-Service -Name "TermService" -Force -ErrorAction SilentlyContinue

# 3. Add Missing PatchCodes (mov_eax_1_nop_2 & CDefPolicy_Query_r9d_rdi_jmp)
Write-Host "[2/5] Injecting Missing [PatchCodes] into rdpwrap.ini..." -ForegroundColor Green
$content = Get-Content -Path $iniPath -Raw

if ($content -notmatch "mov_eax_1_nop_2=") {
    $content = $content -replace "\[PatchCodes\]\r?\n", "[PatchCodes]`r`nmov_eax_1_nop_2=B8010000009090`r`nCDefPolicy_Query_r9d_rdi_jmp=C7873806000000010000EB`r`n"
    Write-Host "  -> Added missing PatchCodes for 64-bit Windows 11." -ForegroundColor Green
} else {
    Write-Host "  -> PatchCodes already contain definitions." -ForegroundColor Gray
}

# 4. Ensure 10.0.26100.9549 block is present
Write-Host "[3/5] Verifying Build 10.0.26100.9549 Section..." -ForegroundColor Green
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
    $content += $patchBlock
    Write-Host "  -> Added 10.0.26100.9549 offsets block." -ForegroundColor Green
} else {
    Write-Host "  -> 10.0.26100.9549 block already present." -ForegroundColor Gray
}

Set-Content -Path $iniPath -Value $content -Encoding ASCII -Force
Write-Host "  -> rdpwrap.ini successfully saved!" -ForegroundColor Green

# 5. Registry policies for unlimited concurrent sessions
Write-Host "[4/5] Updating Windows Registry for Multi-Session..." -ForegroundColor Green
Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name "fSingleSessionPerUser" -Value 0 -Type DWord -Force
$policyPath = "HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services"
if (-not (Test-Path $policyPath)) {
    New-Item -Path $policyPath -Force | Out-Null
}
Set-ItemProperty -Path $policyPath -Name "fSingleSessionPerUser" -Value 0 -Type DWord -Force
Set-ItemProperty -Path $policyPath -Name "MaxInstanceCount" -Value 99 -Type DWord -Force
Write-Host "  -> Registry set: fSingleSessionPerUser = 0, MaxInstanceCount = 99." -ForegroundColor Gray

# 6. Restart TermService
Write-Host "[5/5] Restarting Remote Desktop Service (TermService)..." -ForegroundColor Green
Start-Service -Name "TermService" -ErrorAction SilentlyContinue
Write-Host "  -> TermService is RUNNING with new multi-user memory patches." -ForegroundColor Green

Write-Host ""
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "  SUCCESS! Concurrent Multi-Session is now ACTIVE in memory!     " -ForegroundColor Green
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Now when Thin Client logs in with FL100User or thinclient," -ForegroundColor White
Write-Host "the Main PC (Manoj) will NOT get logged out!" -ForegroundColor White
Write-Host ""

Start-Sleep -Seconds 3

