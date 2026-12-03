# ==============================================================================
# Update [PatchCodes] in C:\Program Files\RDP Wrapper\rdpwrap.ini
# ==============================================================================
$iniPath = "C:\Program Files\RDP Wrapper\rdpwrap.ini"

if (-not (Test-Path $iniPath)) {
    Write-Error "File not found: $iniPath"
    exit 1
}

# 1. Stop TermService first
Write-Host "Stopping TermService..." -ForegroundColor Yellow
Stop-Service -Name "TermService" -Force -ErrorAction SilentlyContinue

# 2. Read contents
$content = Get-Content -Path $iniPath -Raw

# 3. Check if PatchCodes has the needed definitions
$updated = $false
if ($content -notmatch "mov_eax_1_nop_2=") {
    $content = $content -replace "\[PatchCodes\]\r?\n", "[PatchCodes]`r`nmov_eax_1_nop_2=B8010000009090`r`nCDefPolicy_Query_r9d_rdi_jmp=C7873806000000010000EB`r`n"
    $updated = $true
} elseif ($content -notmatch "CDefPolicy_Query_r9d_rdi_jmp=") {
    $content = $content -replace "\[PatchCodes\]\r?\n", "[PatchCodes]`r`nCDefPolicy_Query_r9d_rdi_jmp=C7873806000000010000EB`r`n"
    $updated = $true
}

if ($updated) {
    Set-Content -Path $iniPath -Value $content -Encoding ASCII -Force
    Write-Host "rdpwrap.ini [PatchCodes] successfully updated with missing definitions!" -ForegroundColor Green
} else {
    Write-Host "[PatchCodes] already has the definitions." -ForegroundColor Cyan
}

# 4. Make sure Registry allows multi-user
Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name "fSingleSessionPerUser" -Value 0 -Type DWord -Force
if (-not (Test-Path "HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services")) {
    New-Item -Path "HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services" -Force | Out-Null
}
Set-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services' -Name "fSingleSessionPerUser" -Value 0 -Type DWord -Force

# 5. Restart TermService
Write-Host "Restarting TermService..." -ForegroundColor Yellow
Start-Service -Name "TermService"
Write-Host "TermService restarted successfully." -ForegroundColor Green

