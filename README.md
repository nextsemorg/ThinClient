# NextSem ThinClient Hub 🖥️⚡

**Master Windows 11 Multi-Seat & Thin Client Infrastructure Website and Toolkit**

A complete, high-performance web platform and automation suite for converting a single Windows 11 PC (Pro, Enterprise, or Education) into a centralized terminal host capable of serving 5 to 20+ concurrent Thin Client workstations.

---

## 🌟 Features of the Website

1. **Interactive Architecture & Cost Comparison**:
   - Visual network architecture diagram (Windows 11 Host $\leftrightarrow$ Gigabit Switch $\leftrightarrow$ Thin Client Terminals).
   - Side-by-side ROI and electricity comparison (Saves up to 85% power and 70% capital expenditure).
2. **Step-by-Step Windows 11 Host Preparation**:
   - Assigning static IP and setting Private network profile.
   - Enabling Remote Desktop Protocol (RDP) & configuring Windows Defender Firewall for Port 3389.
   - Unlocking multi-user concurrent sessions using **SuperRDP2** or **RDP Wrapper**.
   - Group Policy (`gpedit.msc`) tuning for display performance and RAM optimization.
3. **Thin Client Operating Systems & Hardware Options**:
   - **WTware Guide**: Micro-OS (~30MB) that boots in 5 seconds directly to the Windows 11 login prompt via USB or PXE network boot.
   - **Thinstation & Lightweight Linux**: Remmina / FreeRDP auto-start kiosk scripts for repurposed old PCs and laptops.
   - **Raspberry Pi 3B+/4/5**: Low-power (~3.5W) silent endpoint setup with `xfreerdp`.
4. **Interactive Configuration & Script Generators**:
   - **One-Click PowerShell Host Script Generator**: Customizable client count, username prefix, and default password with instant code copy and `.ps1` download.
   - **WTware Profile Generator**: Resolution, audio, and USB flash drive redirection generator with `.config` download.
5. **Dynamic Hardware & RAM Capacity Calculator**:
   - Real-time calculator based on number of clients (1 to 30) and user workload (Basic Office, School Lab, Heavy Design).
   - Recommends Host RAM, CPU cores, NVMe SSD speed, and calculates annual energy bill savings in ₹ and $.
6. **Interactive Diagnostics & Troubleshooting**:
   - Clickable diagnostic cards for common issues (Error 0x204, session conflicts, RDP listener inactive, audio lag, USB pen drive redirection).
   - Searchable FAQ system with instant keyword filtering.

---

## 📂 Project Structure

```
c:\Users\Manoj\nextsemorg\ThinClient/
├── index.html                     # Master interactive responsive single-page web application
├── styles.css                     # Custom dark theme, glassmorphism, glowing badges, code blocks
├── app.js                         # Application logic (calculators, generators, tab switcher, diagnostics)
├── package.json                   # NPM configuration and zero-dependency preview server
├── README.md                      # Documentation & deployment guide
├── assets/
│   └── favicon.svg                # NextSem ThinClient high-res SVG brand mark
└── scripts/
    ├── setup-windows11-host.ps1   # Production-tested PowerShell script to automate Windows 11 Host setup
    └── test-rdp-connection.bat    # Diagnostic batch script to verify Port 3389 and RDP service state
```

---

## 🚀 How to Open and Run

### Method 1: Direct Double Click (No Setup Required)
Simply double-click [`index.html`](file:///c:/Users/Manoj/nextsemorg/ThinClient/index.html) to open the website directly in Google Chrome, Microsoft Edge, or any modern web browser.

### Method 2: Local HTTP Server (Zero Dependencies)
Run the built-in Node.js server from PowerShell or terminal:
```powershell
cd c:\Users\Manoj\nextsemorg\ThinClient
npm run serve
```
Then visit: `http://localhost:3005`

---

## 🛠️ Quick Host Setup Using Included Script

Open **PowerShell as Administrator** and execute:
```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
& "c:\Users\Manoj\nextsemorg\ThinClient\scripts\setup-windows11-host.ps1" -NumberOfClients 5
```
This single command will:
1. Turn ON Remote Desktop and start `TermService`.
2. Allow inbound Port 3389 in Windows Firewall.
3. Relax single-session limits.
4. Create 5 local accounts (`Client01` to `Client05`) with default credentials.
5. Add all accounts to the `Remote Desktop Users` security group.
6. Print the exact Host IP to enter on the thin clients.

---
&copy; NextSem Ecosystem &bull; Windows 11 Multi-Seat & Terminal Services Suite

