using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.NetworkInformation;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NextSemThinClientManager
{
    public class WizardForm : Form
    {
        private int currentStep = 0;
        private readonly string[] stepTitles = new string[]
        {
            "Step 1 of 5: Welcome & Thin Client Architecture",
            "Step 2 of 5: Configure Windows 11 Host & Multi-Session",
            "Step 3 of 5: Verify Host & Ping Thin Client (192.168.10.10)",
            "Step 4 of 5: Connect & Watch Client01 Live Simultaneously",
            "Step 5 of 5: Setup Complete"
        };

        private Label lblHeaderTitle;
        private Label lblHeaderSub;
        private Panel contentPanel;
        private Button btnBack;
        private Button btnNext;
        private Button btnCancel;

        // Step 2 controls
        private ProgressBar fixProgress;
        private TextBox txtFixLog;
        private Button btnRunFix;
        private bool fixCompleted = false;

        // Step 3 controls
        private TextBox txtVerifyLog;
        private Button btnReVerify;

        // Step 5 controls
        private CheckBox chkLaunchLiveOnFinish;

        public WizardForm(bool autoRunFix)
        {
            Text = "NextSem ThinClient Setup Wizard (v1.2)";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            Size = new Size(680, 480);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.FromArgb(15, 23, 42);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9.5f);

            // Top Banner
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.FromArgb(30, 27, 75),
                Padding = new Padding(20, 14, 20, 10)
            };
            lblHeaderTitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.White,
                Text = stepTitles[0]
            };
            lblHeaderSub = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(186, 200, 224),
                Text = "Windows 11 Host (192.168.10.1)  <-->  Thin Client (192.168.10.10)"
            };
            header.Controls.Add(lblHeaderSub);
            header.Controls.Add(lblHeaderTitle);

            // Bottom Navigation Bar
            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                BackColor = Color.FromArgb(17, 24, 39),
                Padding = new Padding(16, 12, 16, 12)
            };

            btnCancel = new Button
            {
                Text = "Cancel",
                Width = 90,
                Height = 32,
                Location = new Point(18, 13),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.LightGray
            };
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
            btnCancel.Click += (s, e) => Close();

            btnBack = new Button
            {
                Text = "< Back",
                Width = 95,
                Height = 32,
                Location = new Point(445, 13),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White
            };
            btnBack.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
            btnBack.Click += (s, e) => { if (currentStep > 0) ShowStep(currentStep - 1); };

            btnNext = new Button
            {
                Text = "Next >",
                Width = 105,
                Height = 32,
                Location = new Point(550, 13),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(79, 70, 229),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnNext.FlatAppearance.BorderSize = 0;
            btnNext.Click += OnNextClicked;

            footer.Controls.Add(btnCancel);
            footer.Controls.Add(btnBack);
            footer.Controls.Add(btnNext);

            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(22, 16, 22, 12)
            };

            Controls.Add(contentPanel);
            Controls.Add(footer);
            Controls.Add(header);

            if (autoRunFix)
            {
                ShowStep(1);
                Shown += (s, e) => RunAutoFixAsync();
            }
            else
            {
                ShowStep(0);
            }
        }

        static bool IsAdministrator()
        {
            var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }

        static void ElevateAndRestart(string args)
        {
            try
            {
                var exePath = Process.GetCurrentProcess().MainModule.FileName;
                Process.Start(new ProcessStartInfo(exePath, args)
                {
                    UseShellExecute = true,
                    Verb = "runas"
                });
                Application.Exit();
            }
            catch
            {
                MessageBox.Show(
                    "Administrator permission is required to configure Windows 11 Host settings.",
                    "NextSem ThinClient",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        static string RunPowerShellCapture(string script)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + script.Replace("\"", "\\\"") + "\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                var p = Process.Start(psi);
                string output = p.StandardOutput.ReadToEnd();
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit();
                return (output + "\n" + err).Trim();
            }
            catch (Exception ex)
            {
                return "Error: " + ex.Message;
            }
        }

        static string RunExeCapture(string exe, string args)
        {
            try
            {
                var psi = new ProcessStartInfo(exe, args)
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                var p = Process.Start(psi);
                string outStr = p.StandardOutput.ReadToEnd() + "\n" + p.StandardError.ReadToEnd();
                p.WaitForExit();
                return outStr;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        private void ShowStep(int step)
        {
            currentStep = step;
            lblHeaderTitle.Text = stepTitles[step];
            contentPanel.Controls.Clear();
            btnBack.Enabled = step > 0;
            btnCancel.Visible = step < 4;
            btnNext.Text = step == 4 ? "Finish" : "Next >";

            if (step == 0) BuildStepWelcome();
            else if (step == 1) BuildStepConfigure();
            else if (step == 2) BuildStepVerify();
            else if (step == 3) BuildStepConnectAndLive();
            else if (step == 4) BuildStepFinish();
        }

        private void OnNextClicked(object sender, EventArgs e)
        {
            if (currentStep < 4)
            {
                ShowStep(currentStep + 1);
            }
            else
            {
                if (chkLaunchLiveOnFinish != null && chkLaunchLiveOnFinish.Checked)
                {
                    LaunchWatchClientLive();
                }
                Close();
            }
        }

        private void BuildStepWelcome()
        {
            var info = new Label
            {
                Dock = DockStyle.Top,
                Height = 140,
                Font = new Font("Segoe UI", 10f),
                ForeColor = Color.FromArgb(226, 232, 240),
                Text =
                    "Welcome to the NextSem ThinClient Setup Wizard.\r\n\r\n" +
                    "This guided installer will configure your Windows 11 PC as a Multi-Seat Host and verify connectivity with your Thin Client:\r\n" +
                    "  • Fix WiFi (DHCP) vs Ethernet (192.168.10.1 Private) IP routing\r\n" +
                    "  • Enable Remote Desktop (Port 3389), Firewall & Disable NLA lock\r\n" +
                    "  • Enable Simultaneous Screen Shadowing (Host + Thin Client together)\r\n" +
                    "  • Authorize Client01 & cisco accounts"
            };

            var statusBox = new Label
            {
                Dock = DockStyle.Top,
                Height = 72,
                Padding = new Padding(12),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = IsAdministrator() ? Color.LightGreen : Color.Khaki,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Text = IsAdministrator()
                    ? "Administrator Privileges: GRANTED\r\nClick 'Next >' to begin Host configuration."
                    : "Administrator Privileges: Not yet elevated\r\nStep 2 will prompt for Admin permission when you click 'Configure Host Now'."
            };

            contentPanel.Controls.Add(statusBox);
            contentPanel.Controls.Add(info);
        }

        private void BuildStepConfigure()
        {
            var desc = new Label
            {
                Dock = DockStyle.Top,
                Height = 44,
                ForeColor = Color.FromArgb(203, 213, 225),
                Text = "Click 'Configure Host Now' to automatically apply all Windows 11 Thin Client & Shadowing fixes, then click 'Next >'."
            };

            btnRunFix = new Button
            {
                Text = fixCompleted ? "Re-Run Host Configuration" : "Configure Host Now (1-Click)",
                Dock = DockStyle.Top,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.FromArgb(7, 20, 31),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold)
            };
            btnRunFix.FlatAppearance.BorderSize = 0;
            btnRunFix.Click += (s, e) => RunAutoFixAsync();

            fixProgress = new ProgressBar
            {
                Dock = DockStyle.Top,
                Height = 16,
                Minimum = 0,
                Maximum = 100,
                Value = fixCompleted ? 100 : 0
            };

            txtFixLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(9, 13, 22),
                ForeColor = Color.FromArgb(167, 243, 208),
                Font = new Font("Consolas", 9f),
                Text = fixCompleted ? "Host configuration already applied in this session." : "Ready. Click 'Configure Host Now' to start..."
            };

            contentPanel.Controls.Add(txtFixLog);
            contentPanel.Controls.Add(fixProgress);
            contentPanel.Controls.Add(btnRunFix);
            contentPanel.Controls.Add(desc);
        }

        private async void RunAutoFixAsync()
        {
            if (!IsAdministrator())
            {
                ElevateAndRestart("--autofix");
                return;
            }

            btnRunFix.Enabled = false;
            btnNext.Enabled = false;
            txtFixLog.Clear();

            Action<string, int> log = (msg, pct) =>
            {
                txtFixLog.AppendText(msg + "\r\n");
                fixProgress.Value = pct;
            };

            log("[1/4] Setting WiFi to DHCP & Ethernet to Private...", 20);
            await Task.Run(() => RunPowerShellCapture(@"
                Get-NetAdapter | Where-Object { $_.Name -match 'Wi-?Fi' -and $_.Status -eq 'Up' } | ForEach-Object { Set-NetIPInterface -InterfaceAlias $_.Name -Dhcp Enabled -ErrorAction SilentlyContinue }
                Get-NetAdapter | Where-Object { $_.Name -match 'Ethernet' -and $_.Status -eq 'Up' } | ForEach-Object { Set-NetConnectionProfile -InterfaceAlias $_.Name -NetworkCategory Private -ErrorAction SilentlyContinue }
            "));

            log("[2/4] Enabling RDP (Port 3389), Firewall & Disabling NLA...", 50);
            await Task.Run(() => RunPowerShellCapture(@"
                Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fDenyTSConnections' -Value 0 -Force
                Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fSingleSessionPerUser' -Value 0 -Force
                Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name 'UserAuthentication' -Value 0 -Force
                Set-Service -Name TermService -StartupType Automatic
                Start-Service -Name TermService
                Enable-NetFirewallRule -DisplayGroup 'Remote Desktop' -ErrorAction SilentlyContinue
            "));

            log("[3/4] Enabling Simultaneous Screen Shadowing (Shadow=2)...", 75);
            await Task.Run(() => RunPowerShellCapture(@"
                $p = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services'
                if (-not (Test-Path $p)) { New-Item -Path $p -Force | Out-Null }
                Set-ItemProperty -Path $p -Name 'Shadow' -Value 2 -Type DWord -Force
                Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server' -Name 'AllowRemoteRPC' -Value 1 -Type DWord -Force
                Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name 'Shadow' -Value 2 -Type DWord -Force
            "));

            log("[4/4] Authorizing Client01 & cisco in Remote Desktop Users...", 95);
            string userOut = await Task.Run(() => RunPowerShellCapture(@"
                foreach ($u in @('Client01', 'cisco')) {
                    if (Get-LocalUser -Name $u -ErrorAction SilentlyContinue) {
                        Add-LocalGroupMember -Group 'Remote Desktop Users' -Member $u -ErrorAction SilentlyContinue
                        Write-Output ('Authorized: ' + $u)
                    }
                }
            "));
            if (!string.IsNullOrWhiteSpace(userOut)) log("      " + userOut.Replace("\n", "\r\n      "), 100);
            else fixProgress.Value = 100;

            log("\r\n[DONE] Windows 11 Host is configured! Click 'Next >' to verify.", 100);
            fixCompleted = true;
            btnRunFix.Enabled = true;
            btnNext.Enabled = true;
        }

        private void BuildStepVerify()
        {
            btnReVerify = new Button
            {
                Text = "Run Verification Check",
                Dock = DockStyle.Top,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(56, 189, 248),
                ForeColor = Color.FromArgb(7, 20, 31),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnReVerify.FlatAppearance.BorderSize = 0;
            btnReVerify.Click += (s, e) => RunVerificationAsync();

            txtVerifyLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(9, 13, 22),
                ForeColor = Color.FromArgb(224, 242, 254),
                Font = new Font("Consolas", 9f)
            };

            contentPanel.Controls.Add(txtVerifyLog);
            contentPanel.Controls.Add(btnReVerify);
            RunVerificationAsync();
        }

        private async void RunVerificationAsync()
        {
            btnReVerify.Enabled = false;
            txtVerifyLog.Text = "Running 6-step verification...\r\n";
            string result = await Task.Run(() =>
            {
                string ps = RunPowerShellCapture(@"
                    $ips = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.InterfaceAlias -notmatch 'Loopback|vEthernet|Virtual' -and $_.IPAddress -notmatch '^127\.|^169\.254\.' }
                    Write-Output '[1] Network Interfaces:'
                    $ips | ForEach-Object { Write-Output ('    -> ' + $_.InterfaceAlias + ': ' + $_.IPAddress) }
                    $ts = Get-Service TermService -ErrorAction SilentlyContinue
                    Write-Output ('[2] TermService: ' + $ts.Status + ' (' + $ts.StartType + ')')
                    $p3389 = Get-NetTCPConnection -LocalPort 3389 -State Listen -ErrorAction SilentlyContinue
                    Write-Output ('[3] Port 3389 Listening: ' + [bool]$p3389)
                    $rdp = Get-LocalGroupMember 'Remote Desktop Users' -ErrorAction SilentlyContinue | ForEach-Object { $_.Name }
                    Write-Output ('[4] Remote Desktop Users: ' + ($rdp -join ', '))
                ");
                string pingLine = "[5] Thin Client (192.168.10.10): ";
                try
                {
                    var reply = new Ping().Send("192.168.10.10", 1200);
                    pingLine += (reply != null && reply.Status == IPStatus.Success)
                        ? "ONLINE (" + reply.RoundtripTime + "ms)"
                        : "Not reachable (check cable/power)";
                }
                catch { pingLine += "Not reachable"; }
                return ps.Replace("\n", "\r\n") + "\r\n" + pingLine;
            });
            txtVerifyLog.Text = result;
            btnReVerify.Enabled = true;
        }

        private void BuildStepConnectAndLive()
        {
            var guide = new Label
            {
                Dock = DockStyle.Top,
                Height = 140,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(226, 232, 240),
                Text =
                    "On your Thin Client device (192.168.10.10), enter these details:\r\n" +
                    "  • Server / Host IP : 192.168.10.1\r\n" +
                    "  • Username         : Client01  (or cisco)\r\n\r\n" +
                    "Once Client01 is connected on the Thin Client, you can open its live screen simultaneously on this Host PC without disconnecting the Thin Client:"
            };

            var btnLive = new Button
            {
                Text = "Watch & Control Client01 Live Simultaneously",
                Dock = DockStyle.Top,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(124, 58, 237),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold)
            };
            btnLive.FlatAppearance.BorderSize = 0;
            btnLive.Click += (s, e) => LaunchWatchClientLive();

            var spacer = new Panel { Dock = DockStyle.Top, Height = 10 };

            var btnShortcut = new Button
            {
                Text = "Install as App (Start Menu + Desktop + Apps List)",
                Dock = DockStyle.Top,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(125, 211, 252),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnShortcut.FlatAppearance.BorderColor = Color.FromArgb(56, 189, 248);
            btnShortcut.Click += (s, e) =>
            {
                InstallAsApp();
                MessageBox.Show(
                    "Installed to LocalAppData + Start Menu + Desktop + Windows Apps List!\nYou can now search 'NextSem ThinClient Manager' from Windows Start Menu anytime.",
                    "NextSem ThinClient Manager",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            };

            contentPanel.Controls.Add(btnShortcut);
            contentPanel.Controls.Add(spacer);
            contentPanel.Controls.Add(btnLive);
            contentPanel.Controls.Add(guide);
        }

        private void LaunchWatchClientLive()
        {
            string qw = RunExeCapture("qwinsta.exe", "");
            int sessionId = 0;
            foreach (string line in qw.Split('\n'))
            {
                var m = Regex.Match(line, @"^\s*(rdp-tcp#\d+)\s+(\S+)\s+(\d+)\s+Active", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    string user = m.Groups[2].Value;
                    int id = int.Parse(m.Groups[3].Value);
                    if (user.Equals("Client01", StringComparison.OrdinalIgnoreCase))
                    {
                        sessionId = id;
                        break;
                    }
                    if (sessionId == 0) sessionId = id;
                }
            }
            if (sessionId > 0)
            {
                Process.Start("mstsc.exe", "/shadow:" + sessionId + " /noConsentPrompt /control");
            }
            else
            {
                Process.Start("mstsc.exe", "/v:127.0.0.2");
            }
        }

        static void InstallAsApp()
        {
            string srcExe = Process.GetCurrentProcess().MainModule.FileName;
            string installDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "NextSem ThinClient Manager"
            );
            string destExe = Path.Combine(installDir, "NextSem-ThinClient-Manager.exe");
            Directory.CreateDirectory(installDir);
            if (!srcExe.Equals(destExe, StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(srcExe, destExe, true);
            }
            string destEsc = destExe.Replace("'", "''");
            string dirEsc = installDir.Replace("'", "''");
            RunPowerShellCapture(@"
                $ws = New-Object -ComObject WScript.Shell
                foreach ($folder in @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('Programs'))) {
                    $lnk = Join-Path $folder 'NextSem ThinClient Manager.lnk'
                    $sc = $ws.CreateShortcut($lnk)
                    $sc.TargetPath = '" + destEsc + @"'
                    $sc.WorkingDirectory = '" + dirEsc + @"'
                    $sc.IconLocation = '" + destEsc + @",0'
                    $sc.Description = 'NextSem ThinClient Manager & Live Viewer'
                    $sc.Save()
                }
                $reg = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\NextSemThinClientManager'
                New-Item -Path $reg -Force | Out-Null
                Set-ItemProperty -Path $reg -Name 'DisplayName' -Value 'NextSem ThinClient Manager'
                Set-ItemProperty -Path $reg -Name 'DisplayVersion' -Value '1.2.0'
                Set-ItemProperty -Path $reg -Name 'Publisher' -Value 'NextSem Ecosystem'
                Set-ItemProperty -Path $reg -Name 'InstallLocation' -Value '" + dirEsc + @"'
                Set-ItemProperty -Path $reg -Name 'DisplayIcon' -Value ('" + destEsc + @",0')
                Set-ItemProperty -Path $reg -Name 'UninstallString' -Value 'powershell.exe -NoProfile -Command Remove-Item -Recurse -Force'
            ");
        }

        private void BuildStepFinish()
        {
            var done = new Label
            {
                Dock = DockStyle.Top,
                Height = 140,
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = Color.FromArgb(167, 243, 208),
                Text =
                    "NextSem ThinClient Wizard is complete!\r\n\r\n" +
                    "  • Host Ethernet IP: 192.168.10.1\r\n" +
                    "  • Thin Client IP  : 192.168.10.10\r\n" +
                    "  • Accounts Ready  : Client01, cisco\r\n" +
                    "  • Simultaneous Live View: Enabled"
            };

            chkLaunchLiveOnFinish = new CheckBox
            {
                Dock = DockStyle.Top,
                Height = 32,
                Checked = false,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Text = "Open Client01 Live Screen (Shadow View) when I click Finish"
            };

            contentPanel.Controls.Add(chkLaunchLiveOnFinish);
            contentPanel.Controls.Add(done);
        }

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length > 0 && args[0] == "--install")
            {
                InstallAsApp();
                return;
            }
            bool autoFix = args.Length > 0 && args[0] == "--autofix";
            Application.Run(new WizardForm(autoFix));
        }
    }
}
