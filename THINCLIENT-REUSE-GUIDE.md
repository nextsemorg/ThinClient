# NextSem ThinClient — Complete Reusable Setup & Troubleshooting Guide

This guide saves all verified fixes, IPs, scripts, and simultaneous live-screen commands for future reuse on any Windows 11 Host + Thin Client setup.

---

## 1. Verified Network Topology
| Device | Interface | IP Address | Subnet Mask | Gateway | Notes |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Windows 11 Host** | `Ethernet` | `192.168.10.1` | `255.255.255.0` | *(blank)* | Must be **Private** network profile |
| **Windows 11 Host** | `WiFi` | **DHCP (Auto)** | Auto | Router IP | Never assign `192.168.10.x` manually on WiFi (causes subnet conflict) |
| **Thin Client** | LAN | `192.168.10.10` | `255.255.255.0` | `192.168.10.1` | Connects TO `192.168.10.1` via RDP (`Client01` / `cisco`) |

> **Important Rule (Direction):**
> - Your **Windows 11 PC (`192.168.10.1`)** is the **RDP Server / Host**.
> - Your **Thin Client (`192.168.10.10`)** is the **Client** (does NOT run Port 3389). Always connect **from** the Thin Client **to** `192.168.10.1`.

---

## 2. One-Click Executable (`NextSem-ThinClient-Manager.exe`)
Download from GitHub Releases (`nextsemorg/ThinClient`) or build locally:
- **Guided Interactive Menu**:
  1. **Auto-Fix Everything** (WiFi DHCP, Ethernet `Private`, `TermService`, Port `3389`, Firewall, `UserAuthentication=0`, Shadowing `= 2`, `Client01` & `cisco` in `Remote Desktop Users`)
  2. **6-Step Host Verification + Ping `192.168.10.10`**
  3. **Watch `Client01` Live Simultaneously** (`mstsc /shadow:<ID> /noConsentPrompt /control`)
  4. **Create Desktop Shortcuts**
  5. **Step-by-Step Thin Client Guide**

---

## 3. Manual PowerShell Recovery Commands (Run as Administrator)

```powershell
# 1. Fix WiFi vs Ethernet subnet conflict & set Ethernet Private
Set-NetIPInterface -InterfaceAlias "WiFi 14" -Dhcp Enabled
Set-NetConnectionProfile -InterfaceAlias "Ethernet" -NetworkCategory Private

# 2. Enable RDP, disable NLA for older Thin Clients, and enable Shadowing (simultaneous view)
Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name "fDenyTSConnections" -Value 0
Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name "fSingleSessionPerUser" -Value 0
Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name "UserAuthentication" -Value 0
New-Item -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services' -Force | Out-Null
Set-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services' -Name "Shadow" -Value 2 -Type DWord -Force
Set-Service TermService -StartupType Automatic
Start-Service TermService
Enable-NetFirewallRule -DisplayGroup "Remote Desktop"

# 3. Authorize Client01 & cisco
Add-LocalGroupMember -Group "Remote Desktop Users" -Member "Client01" -ErrorAction SilentlyContinue
Add-LocalGroupMember -Group "Remote Desktop Users" -Member "cisco" -ErrorAction SilentlyContinue
```

---

## 4. Watch & Control `Client01` Simultaneously on Host + Thin Client
```powershell
# Check active Session ID (e.g., rdp-tcp#0 -> ID 2)
qwinsta

# Open live screen on Host PC without disconnecting Thin Client:
mstsc.exe /shadow:2 /noConsentPrompt /control
```
Or double-click **`scripts/open-remote-desktop.ps1`** / **`Watch-Client01-Live.lnk`**.

---

## 5. Multi-Session Unlock (If Windows Build Updates `termsrv.dll`)
If a Windows 11 update (e.g., `10.0.26100.8115`) blocks concurrent sessions:
```cmd
scripts\fix-rdpwrap-26100.bat
scripts\fix-concurrent-kickout.bat
```


---

## Multi-Client Performance Rule (`/learn`)
Running two or more Thin Clients simultaneously must NEVER slow down the Host PC:
- **GPU Offloading**: Enable `bEnumerateHWBeforeSW = 1` and `AVCHardwareEncodePreferred = 1` under `HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services` so RDP screen encoding uses GPU hardware instead of CPU.
- **Foreground Responsiveness**: Set `Win32PrioritySeparation = 38` (`0x26`) under `HKLM:\SYSTEM\CurrentControlSet\Control\PriorityControl`.
- **Lightweight RDP Rendering**: In `Default.rdp`, enable `bitmapcachepersistenable:i:1` and disable heavy window-drag/menu animations (`disable full window drag:i:1`, `disable menu anims:i:1`).
- **No `mstsc` Unknown Publisher Popup**: Launch local test/live view via `mstsc.exe /v:127.0.0.2 /w:1280 /h:720` (with `cmdkey` `TERMSRV/127.0.0.2`) instead of an unsigned `.rdp` file.
