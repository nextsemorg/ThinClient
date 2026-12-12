<#
.SYNOPSIS
  Lists active Thin Client RDP sessions on this Windows 11 host and opens live screen view (Shadowing) on the main PC.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File watch-thinclient-screen.ps1
  powershell -ExecutionPolicy Bypass -File watch-thinclient-screen.ps1 -SessionId 3 -Control
#>
param(
    [int]$SessionId = 0,
    [switch]$Control
)

$ErrorActionPreference = "Continue"

# Auto-elevate to Administrator (required by Windows 11 for mstsc /shadow without Access Denied)
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    $argList = "-ExecutionPolicy Bypass -File `"$PSCommandPath`""
    if ($SessionId -gt 0) { $argList += " -SessionId $SessionId" }
    if ($Control) { $argList += " -Control" }
    Start-Process powershell.exe -ArgumentList $argList -Verb RunAs
    exit 0
}

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  NextSem ThinClient -> Live Screen Monitor (Admin)" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Enable Shadow policies + AllowRemoteRPC
$regPolicy = "HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services"
$regTs = "HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server"
$regRdpTcp = "HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp"

if (-not (Test-Path $regPolicy)) { New-Item -Path $regPolicy -Force | Out-Null }
Set-ItemProperty -Path $regPolicy -Name "Shadow" -Value 2 -Type DWord -Force
if (Test-Path $regTs) { Set-ItemProperty -Path $regTs -Name "AllowRemoteRPC" -Value 1 -Type DWord -Force }
if (Test-Path $regRdpTcp) { Set-ItemProperty -Path $regRdpTcp -Name "Shadow" -Value 2 -Type DWord -Force }
Write-Host "[OK] RDP Shadow & AllowRemoteRPC enabled." -ForegroundColor Green

# 2. Query active sessions
Write-Host "`nActive Windows Sessions:" -ForegroundColor Yellow
$raw = qwinsta 2>&1
$raw | ForEach-Object { Write-Host "  $_" }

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
        Read-Host "Press Enter to close"
        exit 0
    }
}

if ($SessionId -gt 0) {
    $argsList = "/shadow:$SessionId /noConsentPrompt"
    if ($Control) { $argsList += " /control" }
    Write-Host "`n[OPEN] Launching live screen viewer: mstsc $argsList" -ForegroundColor Cyan
    Start-Process "mstsc.exe" -ArgumentList $argsList
    Start-Sleep -Seconds 2
}
