/**
 * NextSem ThinClient Hub - Application Logic
 * Interactive calculators, generators, tab navigation, and diagnostics
 */

document.addEventListener('DOMContentLoaded', () => {
  initTabs();
  initCalculator();
  initScriptGenerator();
  initWTwareGenerator();
  initFaqSearch();
  initDiagnosticFilter();
  initWizard();
});

// ==========================================
// 1. Tab Navigation System
// ==========================================
function initTabs() {
  const tabBtns = document.querySelectorAll('.nav-tab-btn');
  const tabSections = document.querySelectorAll('.tab-section');

  tabBtns.forEach(btn => {
    btn.addEventListener('click', (e) => {
      e.preventDefault();
      const targetId = btn.getAttribute('data-target');

      // Update button active state
      tabBtns.forEach(b => b.classList.remove('active'));
      btn.classList.add('active');

      // Show target section
      tabSections.forEach(sec => {
        if (sec.id === targetId) {
          sec.classList.remove('hidden');
        } else {
          sec.classList.add('hidden');
        }
      });

      // Scroll smoothly to section top
      window.scrollTo({
        top: document.getElementById('main-content-start').offsetTop - 80,
        behavior: 'smooth'
      });
    });
  });
}

// Global function to jump to any tab from any button
window.switchTab = function(targetId) {
  const targetBtn = document.querySelector(`.nav-tab-btn[data-target="${targetId}"]`);
  if (targetBtn) {
    targetBtn.click();
  }
};

// ==========================================
// 2. Hardware & Capacity Calculator
// ==========================================
function initCalculator() {
  const clientSlider = document.getElementById('calc-clients-slider');
  const clientCountDisplay = document.getElementById('calc-clients-count');
  const workloadSelect = document.getElementById('calc-workload');

  if (!clientSlider || !workloadSelect) return;

  function updateCalculations() {
    const clients = parseInt(clientSlider.value, 10);
    clientCountDisplay.textContent = clients;
    const workload = workloadSelect.value;

    let baseRamHost = 8; // GB for Windows 11 host
    let ramPerClient = 2; // Default for basic
    let cpuThreadsPerClient = 1;
    let ssdStoragePerClient = 15; // GB

    if (workload === 'basic') {
      // Browsing, Office, ERP, Billing
      ramPerClient = 2.0;
      cpuThreadsPerClient = 1;
      ssdStoragePerClient = 15;
    } else if (workload === 'school') {
      // School Lab, Coding (Python, VS Code, Scratch), Typing
      ramPerClient = 3.0;
      cpuThreadsPerClient = 1.5;
      ssdStoragePerClient = 25;
    } else if (workload === 'heavy') {
      // Multitasking, Photoshop, Multiple tabs, Video playback
      ramPerClient = 4.5;
      cpuThreadsPerClient = 2.5;
      ssdStoragePerClient = 45;
    }

    // Calculated Specs
    const totalRamRaw = baseRamHost + (clients * ramPerClient);
    // Round to standard RAM stick sizes: 16, 32, 64, 128
    let recommendedRam = 16;
    if (totalRamRaw > 64) recommendedRam = 128;
    else if (totalRamRaw > 32) recommendedRam = 64;
    else if (totalRamRaw > 16) recommendedRam = 32;

    const totalThreads = Math.ceil(4 + (clients * cpuThreadsPerClient));
    const totalCores = Math.ceil(totalThreads / 2);

    let recommendedCpu = "Intel Core i5 (12th/13th Gen) or AMD Ryzen 5 5600G";
    if (clients > 18) {
      recommendedCpu = "Intel Core i9-13900 / 14900 or AMD Ryzen 9 7900X (12C / 24T+)";
    } else if (clients > 10) {
      recommendedCpu = "Intel Core i7-13700 / 14700 or AMD Ryzen 7 5700X / 7700 (8C / 16T)";
    } else if (clients > 6) {
      recommendedCpu = "Intel Core i5-13400 / 14400 or AMD Ryzen 7 5700G (8C / 16T)";
    }

    const totalStorage = Math.ceil(256 + (clients * ssdStoragePerClient));
    let recommendedStorage = "512 GB M.2 NVMe SSD (PCIe 3.0/4.0)";
    if (totalStorage > 512) recommendedStorage = "1 TB M.2 NVMe SSD (PCIe 4.0 - 5000+ MB/s)";
    if (totalStorage > 1000) recommendedStorage = "2 TB M.2 NVMe SSD (PCIe 4.0 TLC)";

    // Energy Savings Calculation
    // Normal Desktop: ~180W average. Thin client: ~7W average.
    // Difference: ~173W saved per client workstation!
    // Operating 8 hours/day, 260 days/year:
    const hoursPerYear = 8 * 260; // 2080 hours
    const kwhSavedPerClient = (173 * hoursPerYear) / 1000; // ~360 kWh
    const totalKwhSaved = Math.round(clients * kwhSavedPerClient);
    const inrSaved = Math.round(totalKwhSaved * 8.5); // Average INR 8.5 per unit
    const usdSaved = Math.round(totalKwhSaved * 0.15); // Average $0.15 per unit

    // Update DOM
    document.getElementById('res-ram').innerHTML = `<span class="text-cyan-400 font-bold">${recommendedRam} GB</span> <span class="text-xs text-slate-400">(${totalRamRaw.toFixed(1)} GB utilized)</span>`;
    document.getElementById('res-cpu').textContent = `${recommendedCpu} (~${totalThreads} Threads recommended)`;
    document.getElementById('res-ssd').textContent = recommendedStorage;
    document.getElementById('res-network').textContent = clients > 12 
      ? "Gigabit Switch with CAT6 cabling (Dedicated Host LAN port)" 
      : "Gigabit Switch (10/100/1000 Mbps) with CAT5e/CAT6";

    document.getElementById('res-power-kwh').textContent = `${totalKwhSaved.toLocaleString()} kWh / Year`;
    document.getElementById('res-power-cost').textContent = `₹${inrSaved.toLocaleString()} (~$${usdSaved.toLocaleString()}) saved annually`;
  }

  clientSlider.addEventListener('input', updateCalculations);
  workloadSelect.addEventListener('change', updateCalculations);
  updateCalculations();
}

// ==========================================
// 3. One-Click PowerShell Script Generator
// ==========================================
function initScriptGenerator() {
  const countInput = document.getElementById('gen-client-count');
  const prefixInput = document.getElementById('gen-username-prefix');
  const passInput = document.getElementById('gen-default-pass');
  const outputElem = document.getElementById('gen-script-output');

  if (!countInput || !outputElem) return;

  function generateScript() {
    const count = parseInt(countInput.value, 10) || 5;
    const prefix = prefixInput.value.trim() || 'Client';
    const pass = passInput.value.trim() || 'User@ThinClient123';

    const scriptText = `# ==============================================================================
# NextSem ThinClient Windows 11 Host Auto-Setup Script
# Target Clients: ${count} | Prefix: ${prefix} | Date: ${new Date().toLocaleDateString()}
# ==============================================================================

# 1. Require Admin Privileges
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Warning "Restarting script with Administrator privileges..."
    Start-Process powershell -Verb RunAs -ArgumentList "-NoProfile -ExecutionPolicy Bypass"
    exit
}

Write-Host ">>> Configuring Windows 11 as Thin Client Host..." -ForegroundColor Cyan

# 2. Enable Remote Desktop & Start Service
Set-ItemProperty -Path 'HKLM:\\System\\CurrentControlSet\\Control\\Terminal Server' -Name "fDenyTSConnections" -Value 0
Set-ItemProperty -Path 'HKLM:\\System\\CurrentControlSet\\Control\\Terminal Server\\WinStations\\RDP-Tcp' -Name "UserAuthentication" -Value 1
Set-Service -Name "TermService" -StartupType Automatic
Start-Service -Name "TermService" -ErrorAction SilentlyContinue

# 3. Allow RDP in Windows Firewall (Port 3389)
Enable-NetFirewallRule -DisplayGroup "Remote Desktop" -ErrorAction SilentlyContinue
New-NetFirewallRule -Name "NextSem_ThinClient_RDP" -DisplayName "NextSem ThinClient RDP (TCP 3389)" -Direction Inbound -Protocol TCP -LocalPort 3389 -Action Allow -Profile Any -ErrorAction SilentlyContinue | Out-Null

# 4. Remove Single Session Lock
Set-ItemProperty -Path 'HKLM:\\System\\CurrentControlSet\\Control\\Terminal Server' -Name "fSingleSessionPerUser" -Value 0 -Type DWord -Force

# 5. Create ${count} Client Accounts with Remote Access
$pass = ConvertTo-SecureString "${pass}" -AsPlainText -Force
1..${count} | ForEach-Object {
    $uName = ("${prefix}{0:D2}" -f $_)
    if (-not (Get-LocalUser -Name $uName -ErrorAction SilentlyContinue)) {
        New-LocalUser -Name $uName -Password $pass -FullName "Thin Client $_" -Description "NextSem Thin Client User" -PasswordNeverExpires | Out-Null
        Write-Host "Created User: $uName" -ForegroundColor Green
    }
    Add-LocalGroupMember -Group "Remote Desktop Users" -Member $uName -ErrorAction SilentlyContinue
}

# 6. Display Host IPv4 Address
Write-Host ""
Write-Host "=== HOST SETUP COMPLETE! ===" -ForegroundColor Yellow
$ips = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.InterfaceAlias -notmatch "Loopback|vEthernet" -and $_.IPAddress -notmatch "^127\\.|^169\\.254" }
Write-Host "Connect your Thin Clients to Host IP:" -ForegroundColor White
$ips | ForEach-Object { Write-Host " -> $($_.InterfaceAlias): $($_.IPAddress)" -ForegroundColor Cyan }
Write-Host "Credentials: Username: ${prefix}01 to ${prefix}${String(count).padStart(2, '0')} | Password: ${pass}" -ForegroundColor Yellow
pause`;

    outputElem.textContent = scriptText;
  }

  countInput.addEventListener('input', generateScript);
  prefixInput.addEventListener('input', generateScript);
  passInput.addEventListener('input', generateScript);
  generateScript();

  // Download .ps1 button
  const downloadBtn = document.getElementById('btn-download-ps1');
  if (downloadBtn) {
    downloadBtn.addEventListener('click', () => {
      const blob = new Blob([outputElem.textContent], { type: 'text/plain;charset=utf-8' });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'setup-windows11-host.ps1';
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
      showToast('Downloaded setup-windows11-host.ps1 successfully!');
    });
  }
}

// ==========================================
// 4. WTware Config File Generator
// ==========================================
function initWTwareGenerator() {
  const hostIpInput = document.getElementById('wt-host-ip');
  const resSelect = document.getElementById('wt-resolution');
  const audioCheck = document.getElementById('wt-audio');
  const usbCheck = document.getElementById('wt-usb');
  const printerCheck = document.getElementById('wt-printer');
  const wtOutput = document.getElementById('wt-config-output');

  if (!hostIpInput || !wtOutput) return;

  function generateWTwareConfig() {
    const ip = hostIpInput.value.trim() || '192.168.1.100';
    const res = resSelect.value;
    const audio = audioCheck.checked ? 'on' : 'off';
    const usb = usbCheck.checked ? 'disk=usb' : '; disk=usb (disabled)';
    const printer = printerCheck.checked ? 'printer=usb' : '; printer=usb (disabled)';

    const config = `; =======================================================
; WTware Thin Client Configuration Profile
; Generated by NextSem ThinClient Hub
; =======================================================

; 1. Windows 11 Terminal Server Host IP
server=${ip}

; 2. Screen Display Configuration
display=${res}
bpp=32

; 3. Audio & Multimedia Redirection
sound=${audio}
microphone=${audio}

; 4. Peripheral Redirection (Pen Drives & Printers)
${usb}
${printer}

; 5. Performance & Network Optimization
reconnect=1
graphic=g
turnoffmenu=on
`;

    wtOutput.textContent = config;
  }

  [hostIpInput, resSelect, audioCheck, usbCheck, printerCheck].forEach(elem => {
    elem.addEventListener('input', generateWTwareConfig);
    elem.addEventListener('change', generateWTwareConfig);
  });
  generateWTwareConfig();

  // Download wtware.config button
  const downloadWtBtn = document.getElementById('btn-download-wtware');
  if (downloadWtBtn) {
    downloadWtBtn.addEventListener('click', () => {
      const blob = new Blob([wtOutput.textContent], { type: 'text/plain;charset=utf-8' });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'wtware.config';
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
      showToast('Downloaded wtware.config successfully!');
    });
  }
}

// ==========================================
// 5. Interactive Diagnostic Filter
// ==========================================
function initDiagnosticFilter() {
  const issueCards = document.querySelectorAll('.diagnostic-card');
  const solutionBox = document.getElementById('diagnostic-solution');

  if (!issueCards.length || !solutionBox) return;

  const solutions = {
    'err-cant-connect': {
      title: 'Fix: Remote Desktop Can\'t Connect (Error 0x204 / Timeout)',
      steps: [
        '<strong>1. Verify Host IP:</strong> Run <code>ipconfig</code> on Windows 11. Make sure client is connecting to the correct LAN IP (e.g. 192.168.1.X), not a 127.0.0.1 or public IP.',
        '<strong>2. Check Network Profile:</strong> In Windows 11 Settings > Network & Internet > Ethernet/Wi-Fi, ensure the profile is set to <strong>Private</strong>. Public profile blocks RDP by default.',
        '<strong>3. Check Firewall Port:</strong> Open PowerShell as Admin and run: <code>Enable-NetFirewallRule -DisplayGroup "Remote Desktop"</code>',
        '<strong>4. Ping Test:</strong> Test connectivity by pinging the Windows 11 IP from another machine on the LAN.'
      ]
    },
    'err-single-session': {
      title: 'Fix: "Another user is currently logged in" (Single Session Conflict)',
      steps: [
        '<strong>1. The Cause:</strong> Standard Windows 11 only permits 1 active interactive user session out of the box.',
        '<strong>2. Multi-Session Solution:</strong> Download and install <strong>SuperRDP2</strong> or <strong>RDP Wrapper Library</strong> from GitHub.',
        '<strong>3. Check RDPConf:</strong> Open <code>RDPConf.exe</code>. All indicators (Wrapper State, Service State, Listener State) must be <span class="text-emerald-400 font-bold">[Fully Supported]</span>.',
        '<strong>4. Group Policy Check:</strong> Run <code>gpedit.msc</code> > Computer Configuration > Admin Templates > Windows Components > Remote Desktop Services > Remote Desktop Session Host > Connections > Set "Restrict to single session" to <strong>Disabled</strong>.'
      ]
    },
    'err-no-audio': {
      title: 'Fix: No Sound or Lagging Audio on Thin Client',
      steps: [
        '<strong>1. Host Audio Service:</strong> In Windows 11, run <code>services.msc</code> and verify "Windows Audio" and "Remote Desktop Audio Video Redirection" are Running.',
        '<strong>2. Group Policy Audio Redirection:</strong> In <code>gpedit.msc</code> > Remote Desktop Session Host > Device and Resource Redirection > Ensure "Do not allow audio and video playback redirection" is set to <strong>Disabled</strong>.',
        '<strong>3. WTware Audio Setting:</strong> Make sure <code>sound=on</code> is present in your <code>wtware.config</code> file.',
        '<strong>4. RDP Client Settings:</strong> If using Windows Remote Desktop client, go to "Local Resources" tab > Remote audio > Settings > Select "Play on this computer".'
      ]
    },
    'err-usb-pendrive': {
      title: 'Fix: USB Pen Drive Plugged into Thin Client Does Not Show Up',
      steps: [
        '<strong>1. WTware Disk Parameter:</strong> In your thin client configuration, ensure <code>disk=usb</code> is added.',
        '<strong>2. Windows 11 Host Policy:</strong> In <code>gpedit.msc</code> > Remote Desktop Session Host > Device and Resource Redirection > Set "Do not allow drive redirection" to <strong>Disabled</strong>.',
        '<strong>3. File Explorer Check:</strong> Inside the RDP session, open "This PC". The client\'s USB drive will appear under "Redirected drives and folders" as <code>//tsclient/USB-Drive</code>.',
        '<strong>4. Test Different USB Port:</strong> Some older thin clients have front USB ports connected to non-powered hubs. Try rear motherboard USB ports.'
      ]
    },
    'err-rdpwrap-listener': {
      title: 'Fix: RDP Wrapper Shows [Listener: Not Listening] or [Not Supported]',
      steps: [
        '<strong>1. The Cause:</strong> Windows 11 Cumulative Updates (e.g., 23H2/24H2) update <code>termsrv.dll</code> to a newer build version not in the default <code>rdpwrap.ini</code>.',
        '<strong>2. Solution:</strong> Download the latest community-updated <code>rdpwrap.ini</code> file (from the active GitHub fork or issue tracker) and replace the one in <code>C:\\Program Files\\RDP Wrapper\\rdpwrap.ini</code>.',
        '<strong>3. Restart TermService:</strong> Open Command Prompt as Admin and run:<br><code>net stop termservice && net start termservice</code>',
        '<strong>4. Alternative (Recommended for Windows 11 23H2/24H2):</strong> Use <strong>SuperRDP2</strong> which automatically hooks the symbols dynamically without requiring manual .ini edits.'
      ]
    }
  };

  issueCards.forEach(card => {
    card.addEventListener('click', () => {
      issueCards.forEach(c => c.classList.remove('border-cyan-500', 'bg-slate-800/80'));
      card.classList.add('border-cyan-500', 'bg-slate-800/80');

      const issueKey = card.getAttribute('data-issue');
      const sol = solutions[issueKey];
      if (sol) {
        let html = `
          <div class="p-6 rounded-xl bg-slate-900/90 border border-cyan-500/30">
            <h4 class="text-lg font-bold text-cyan-400 mb-4 flex items-center gap-2">
              <svg class="w-5 h-5 text-emerald-400" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z"></path></svg>
              ${sol.title}
            </h4>
            <div class="space-y-3 text-slate-300 text-sm">
              ${sol.steps.map(step => `<div class="p-3 bg-slate-800/50 rounded-lg border border-slate-700/50">${step}</div>`).join('')}
            </div>
          </div>
        `;
        solutionBox.innerHTML = html;
        solutionBox.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
      }
    });
  });
}

// ==========================================
// 6. Real-time Search Across FAQs
// ==========================================
function initFaqSearch() {
  const searchInput = document.getElementById('faq-search-input');
  const faqItems = document.querySelectorAll('.faq-item');

  if (!searchInput) return;

  searchInput.addEventListener('input', () => {
    const query = searchInput.value.toLowerCase().trim();
    faqItems.forEach(item => {
      const text = item.textContent.toLowerCase();
      if (text.includes(query)) {
        item.classList.remove('hidden');
      } else {
        item.classList.add('hidden');
      }
    });
  });
}

// ==========================================
// 7. Clipboard Copy Helper & Toast
// ==========================================
window.copyToClipboard = function(targetId) {
  const elem = document.getElementById(targetId);
  if (!elem) return;
  const text = elem.textContent || elem.value;

  navigator.clipboard.writeText(text).then(() => {
    showToast('Copied to clipboard!');
  }).catch(() => {
    // Fallback
    const textarea = document.createElement('textarea');
    textarea.value = text;
    document.body.appendChild(textarea);
    textarea.select();
    document.execCommand('copy');
    document.body.removeChild(textarea);
    showToast('Copied to clipboard!');
  });
};

function showToast(message) {
  let toast = document.getElementById('toast-notification');
  if (!toast) {
    toast = document.createElement('div');
    toast.id = 'toast-notification';
    document.body.appendChild(toast);
  }
  toast.innerHTML = `
    <svg class="w-5 h-5 text-cyan-400" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 13l4 4L19 7"></path></svg>
    <span>${message}</span>
  `;
  toast.classList.add('show');
  setTimeout(() => {
    toast.classList.remove('show');
  }, 3000);
}

// ==========================================
// 8. Interactive Step-by-Step Verifier System
// ==========================================
function initWizard() {
  const TOTAL_STEPS = 5;
  const storageKey = 'nextsem_thinclient_wizard_steps';
  let verifiedSteps = {};

  try {
    const saved = localStorage.getItem(storageKey);
    if (saved) verifiedSteps = JSON.parse(saved);
  } catch (e) {
    verifiedSteps = {};
  }

  function updateWizardUI() {
    let completedCount = 0;
    for (let i = 1; i <= TOTAL_STEPS; i++) {
      const isDone = !!verifiedSteps[i];
      if (isDone) completedCount++;

      const stepCard = document.getElementById(`step-card-${i}`);
      const stepBadge = document.getElementById(`step-badge-${i}`);
      const verifyBtn = document.getElementById(`btn-verify-step-${i}`);

      if (stepCard) {
        if (isDone) {
          stepCard.classList.add('completed-step');
          stepCard.classList.remove('active-step');
        } else {
          stepCard.classList.remove('completed-step');
        }
      }

      if (stepBadge) {
        if (isDone) {
          stepBadge.textContent = 'VERIFIED ✔';
          stepBadge.className = 'step-badge-status bg-emerald-500/20 text-emerald-400 border border-emerald-500/40';
        } else {
          stepBadge.textContent = 'PENDING CHECK';
          stepBadge.className = 'step-badge-status bg-amber-500/20 text-amber-400 border border-amber-500/40';
        }
      }

      if (verifyBtn) {
        if (isDone) {
          verifyBtn.innerHTML = `<span>✔ Step ${i} Verified</span> <span class="text-xs text-emerald-300">(Click to Re-check)</span>`;
          verifyBtn.className = 'px-4 py-2 rounded-lg bg-emerald-950 border border-emerald-500/50 text-emerald-300 text-xs font-bold hover:bg-emerald-900/60 transition-all flex items-center gap-2';
        } else {
          verifyBtn.innerHTML = `<span>Verify &amp; Mark Complete &rarr;</span>`;
          verifyBtn.className = 'px-4 py-2 rounded-lg bg-gradient-to-r from-cyan-500 to-blue-600 hover:from-cyan-400 hover:to-blue-500 text-white text-xs font-bold shadow-md shadow-cyan-500/20 transition-all flex items-center gap-2';
        }
      }
    }

    const pct = Math.round((completedCount / TOTAL_STEPS) * 100);
    const progressBar = document.getElementById('wizard-progress-bar');
    const progressText = document.getElementById('wizard-progress-percent');
    const stepsStatus = document.getElementById('wizard-steps-status');
    const allDoneBanner = document.getElementById('wizard-all-done-banner');

    if (progressBar) progressBar.style.width = `${pct}%`;
    if (progressText) progressText.textContent = `${pct}% Complete`;
    if (stepsStatus) stepsStatus.textContent = `${completedCount} of ${TOTAL_STEPS} Steps Verified`;

    if (allDoneBanner) {
      if (completedCount === TOTAL_STEPS) {
        allDoneBanner.classList.remove('hidden');
      } else {
        allDoneBanner.classList.add('hidden');
      }
    }
  }

  // Bind verify buttons
  for (let i = 1; i <= TOTAL_STEPS; i++) {
    const btn = document.getElementById(`btn-verify-step-${i}`);
    if (btn) {
      btn.addEventListener('click', () => {
        const currentlyDone = !!verifiedSteps[i];
        verifiedSteps[i] = !currentlyDone;
        localStorage.setItem(storageKey, JSON.stringify(verifiedSteps));
        updateWizardUI();

        if (!currentlyDone) {
          showToast(`Step ${i} Verified!`);
          // Scroll to next step if not last
          if (i < TOTAL_STEPS) {
            const nextCard = document.getElementById(`step-card-${i + 1}`);
            if (nextCard) {
              nextCard.scrollIntoView({ behavior: 'smooth', block: 'center' });
              nextCard.classList.add('active-step');
            }
          }
        }
      });
    }
  }

  // Reset Progress Button
  const resetBtn = document.getElementById('btn-reset-wizard');
  if (resetBtn) {
    resetBtn.addEventListener('click', () => {
      verifiedSteps = {};
      localStorage.removeItem(storageKey);
      updateWizardUI();
      showToast('Wizard progress reset. You can verify from Step 1 again.');
    });
  }

  // Sync Host IP Input in Step 1
  const hostIpInput = document.getElementById('step-host-ip');
  if (hostIpInput) {
    hostIpInput.addEventListener('input', () => {
      const val = hostIpInput.value.trim();
      if (val) {
        const wtIp = document.getElementById('wt-host-ip');
        if (wtIp) wtIp.value = val;
        // update all sync spans
        document.querySelectorAll('.sync-host-ip').forEach(s => s.textContent = val);
      }
    });
  }

  updateWizardUI();
}
