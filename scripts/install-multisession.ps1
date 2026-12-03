# ==============================================================================
# NextSem ThinClient: Automated Multi-Session Installer & Defender Configurator
# Purpose: Configure Windows Defender exclusions and setup Multi-User RDP
# ==============================================================================

# 1. Require Admin
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Warning "Administrator privileges required. Requesting elevation..."
    Start-Process powershell -Verb RunAs -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`""
    exit
}

Clear-Host
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "   NextSem ThinClient: Multi-User Concurrent Session Installer   " -ForegroundColor Yellow
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host ""

$toolsDir = Join-Path (Split-Path $PSScriptRoot -Parent) "tools"
$installDir = "C:\Program Files\RDP Wrapper"

# 2. Add Windows Defender Exclusions so it is not deleted
Write-Host "[1/4] Adding Windows Defender folder exclusions..." -ForegroundColor Green
try {
    Add-MpPreference -ExclusionPath $toolsDir -ErrorAction SilentlyContinue
    Add-MpPreference -ExclusionPath $installDir -ErrorAction SilentlyContinue
    Add-MpPreference -ExclusionProcess "RDPWInst.exe" -ErrorAction SilentlyContinue
    Add-MpPreference -ExclusionProcess "RDPConf.exe" -ErrorAction SilentlyContinue
    Write-Host "  -> Exclusions successfully added for multi-session tools." -ForegroundColor Gray
} catch {
    Write-Warning "Could not update Defender exclusions automatically. You may need to allow the file in Windows Security."
}

# 3. Check for SuperRDP2 or RDPWrap zip
Write-Host "[2/4] Checking installer files in tools folder..." -ForegroundColor Green
$superZip = Join-Path $toolsDir "SuperRDP2.zip"
$extractPath = Join-Path $toolsDir "SuperRDP2"

if (Test-Path $superZip) {
    Write-Host "  -> Found SuperRDP2.zip ($([math]::round((Get-Item $superZip).Length / 1MB, 2)) MB)" -ForegroundColor Gray
    Write-Host "  -> Extracting SuperRDP2..." -ForegroundColor Gray
    try {
        Expand-Archive -Path $superZip -DestinationPath $extractPath -Force
        Write-Host "  -> Successfully extracted to: $extractPath" -ForegroundColor Green
    } catch {
        Write-Error "Failed to extract: $_"
    }
} else {
    Write-Host "  -> SuperRDP2.zip not found. Downloading latest release from GitHub..." -ForegroundColor Yellow
    try {
        $downloadUrl = "https://github.com/anhkgg/SuperRDP/releases/download/v2.1.0.1/SuperRDP2.zip"
        Invoke-WebRequest -Uri $downloadUrl -OutFile $superZip -UserAgent "Mozilla/5.0"
        Expand-Archive -Path $superZip -DestinationPath $extractPath -Force
        Write-Host "  -> Downloaded and extracted successfully!" -ForegroundColor Green
    } catch {
        Write-Warning "Auto-download failed: $_"
        Write-Host "Please download manually from: https://github.com/anhkgg/SuperRDP/releases" -ForegroundColor Cyan
    }
}

# 4. Run Installer
Write-Host "[3/4] Installing Multi-Session Patch..." -ForegroundColor Green
$batInstaller = Get-ChildItem -Path $extractPath -Filter "*install*.bat" -Recurse | Select-Object -First 1

if ($batInstaller) {
    Write-Host "  -> Running $($batInstaller.FullName)..." -ForegroundColor Cyan
    Start-Process cmd.exe -ArgumentList "/c `"$($batInstaller.FullName)`"" -Wait -Verb RunAs
} else {
    Write-Warning "Could not find install.bat automatically in $extractPath."
}

# 5. Open Verification Tool
Write-Host "[4/4] Opening Verification Tool (RDPConf)..." -ForegroundColor Green
$rdpConf = Get-ChildItem -Path "C:\Program Files\RDP Wrapper", $extractPath -Filter "RDPConf.exe" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1

if ($rdpConf) {
    Write-Host "  -> Launching $($rdpConf.FullName)..." -ForegroundColor Green
    Start-Process $rdpConf.FullName
} else {
    Write-Host "  -> RDPConf.exe will be available after install completes." -ForegroundColor Gray
}

Write-Host ""
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "Setup Completed! Check RDPConf to verify all 3 indicators are GREEN." -ForegroundColor Yellow
Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host ""
pause

