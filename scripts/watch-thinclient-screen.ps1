<#
.SYNOPSIS
  Lists active Thin Client RDP sessions on this Windows 11 host and opens live screen view (Shadowing) on the main PC.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File watch-thinclient-screen.ps1
  powershell -ExecutionPolicy Bypass -File watch-thinclient-screen.ps1 -SessionId 2 -Control
#>
param(
    [int]$SessionId = 0,
    [switch]$Control
)

$ErrorActionPreference = "Continue"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  NextSem ThinClient -> Live Screen Monitor (RDP Shadow)" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Ensure Shadow Policy allows viewing without student consent prompt (Shadow = 2: Full Control without consent; 4: View Only without consent)
$regPath = "HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services"
try {
    if (-not (Test-Path $regPath)) { New-Item -Path $regPath -Force | Out-Null }
    $curr = (Get-ItemProperty -Path $regPath -Name "Shadow" -ErrorAction SilentlyContinue).Shadow
    if ($curr -ne 2 -and $curr -ne 4) {
        Set-ItemProperty -Path $regPath -Name "Shadow" -Value 2 -Type DWord -ErrorAction Stop
        Write-Host "[OK] Enabled silent RDP Shadow policy (Shadow=2) for Teacher view." -ForegroundColor Green
    } else {
        Write-Host "[OK] RDP Shadow policy already enabled (Shadow=$curr)." -ForegroundColor Green
    }
} catch {
    Write-Host "[INFO] Silent policy set karne ke liye 1 baar 'Run as Administrator' chalayein (varna student screen par Allow popup aayega)." -ForegroundColor Yellow
}

# 2. Query active sessions
Write-Host "`nActive Windows Sessions:" -ForegroundColor Yellow
$raw = qwinsta 2>&1
$raw | ForEach-Object { Write-Host "  $_" }

# Parse active rdp-tcp sessions
$rdpSessions = @()
foreach ($line in $raw) {
    if ($line -match '^\s*(rdp-tcp#\d+)\s+(\S+)\s+(\d+)\s+Active') {
        $rdpSessions += [PSCustomObject]@{ SessionName = $Matches[1]; User = $Matches[2]; Id = [int]$Matches[3] }
    }
}

if ($SessionId -le 0) {
    if ($rdpSessions.Count -eq 1) {
        $SessionId = $rdpSessions[0].Id
        Write-Host "`nAuto-selected Thin Client: $($rdpSessions[0].User) (ID $SessionId)" -ForegroundColor Green
    } elseif ($rdpSessions.Count -gt 1) {
        $inputId = Read-Host "`nJis Thin Client ki screen dekhni hai uska ID number enter karein"
        if ($inputId -match '^\d+$') { $SessionId = [int]$inputId }
    } else {
        Write-Host "`n[WARN] Abhi koi active Thin Client RDP session connected nahi hai." -ForegroundColor Yellow
        Write-Host "       Jab koi Thin Client login kare, tab ye script dubara chalayein." -ForegroundColor White
        exit 0
    }
}

if ($SessionId -gt 0) {
    $argsList = "/shadow:$SessionId /noConsentPrompt"
    if ($Control) { $argsList += " /control" }
    Write-Host "`n[OPEN] Launching live screen viewer: mstsc $argsList" -ForegroundColor Cyan
    Start-Process "mstsc.exe" -ArgumentList $argsList
}
