param(
    [string]$TargetUser = "Client01",
    [string]$FallbackIP = "127.0.0.2"
)

# Check if Client01 (or any active Thin Client RDP session) is already running
$raw = qwinsta 2>&1
$activeId = 0
foreach ($line in $raw) {
    if ($line -match '^\s*(rdp-tcp#\d+)\s+(\S+)\s+(\d+)\s+Active') {
        $u = $Matches[2]
        $id = [int]$Matches[3]
        if ($u -ieq $TargetUser) {
            $activeId = $id
            break
        }
        if ($activeId -eq 0) { $activeId = $id }
    }
}

if ($activeId -gt 0) {
    # Simultaneously open the live Thin Client screen on this Host PC (with control, without kicking Client01 off)
    $watchScript = Join-Path $PSScriptRoot "watch-thinclient-screen.ps1"
    if (Test-Path $watchScript) {
        Start-Process "powershell.exe" -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$watchScript`" -SessionId $activeId -Control"
    } else {
        Start-Process "mstsc.exe" -ArgumentList "/shadow:$activeId /noConsentPrompt /control"
    }
} else {
    # No active Thin Client session yet — open standard Remote Desktop test window
    Start-Process "mstsc.exe" -ArgumentList "/v:$FallbackIP"
}
