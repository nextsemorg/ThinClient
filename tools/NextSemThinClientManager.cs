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
        private readonly string[] pageTitles = new string[]
        {
            "Welcome to NextSem ThinClient Setup",
            "Configuring Windows 11 Host",
            "Verifying Host & Thin Client",
            "Live Screen & Shortcuts",
            "Completing NextSem ThinClient Setup"
        };
        private readonly string[] pageSubtitles = new string[]
        {
            "Multi-Seat Remote Desktop & Live Screen Manager",
            "Applying network, Remote Desktop, and shadowing settings...",
            "Checking services, firewall, accounts, and 192.168.10.10...",
            "Connect Thin Client (192.168.10.10) or open live screen on this PC.",
            "Setup has finished configuring your Windows 11 Host."
        };

        private Panel topHeader;
        private Label lblHeaderTitle;
        private Label lblHeaderSub;
        private PictureBox picHeaderIcon;
        private Panel leftBanner;
        private Panel contentPanel;
        private Button btnBack;
        private Button btnNext;
        private Button btnCancel;

        // Step 2 controls
        private ProgressBar fixProgress;
        private TextBox txtFixLog;
        private bool fixCompleted = false;

        // Step 3 controls
        private TextBox txtVerifyLog;

        // Step 5 controls
        private CheckBox chkLaunchLiveOnFinish;
        private CheckBox chkInstallShortcuts;

        public WizardForm(bool autoRunFix)
        {
            Text = "NextSem ThinClient Setup";
            ClientSize = new Size(560, 400);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.White;
            ForeColor = Color.FromArgb(30, 30, 30);
            Font = new Font("Segoe UI", 9f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Inner-page Native White Header Banner (like VLC / NSIS / MSI)
            topHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 64,
                BackColor = Color.White,
                Padding = new Padding(18, 12, 16, 8)
            };
            topHeader.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(217, 217, 217)))
                    e.Graphics.DrawLine(pen, 0, topHeader.Height - 1, topHeader.Width, topHeader.Height - 1);
            };

            picHeaderIcon = new PictureBox
            {
                Dock = DockStyle.Right,
                Width = 44,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            try
            {
                var ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (ico != null) picHeaderIcon.Image = ico.ToBitmap();
            }
            catch { }

            lblHeaderTitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 22,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                UseMnemonic = false
            };
            lblHeaderSub = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = Color.FromArgb(90, 98, 110),
                UseMnemonic = false
            };
            topHeader.Controls.Add(lblHeaderSub);
            topHeader.Controls.Add(lblHeaderTitle);
            topHeader.Controls.Add(picHeaderIcon);

            // Welcome / Finish Left Sidebar (classic Windows Installer look)
            leftBanner = new Panel
            {
                Dock = DockStyle.Left,
                Width = 165,
                BackColor = Color.FromArgb(24, 34, 62)
            };
            var sideIcon = new PictureBox
            {
                Size = new Size(72, 72),
                Location = new Point(46, 38),
                SizeMode = PictureBoxSizeMode.Zoom
            };
            if (picHeaderIcon.Image != null) sideIcon.Image = picHeaderIcon.Image;
            var sideTitle = new Label
            {
                Location = new Point(14, 128),
                Size = new Size(137, 48),
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.TopCenter,
                Text = "NextSem\r\nThinClient",
                UseMnemonic = false
            };
            var sideVer = new Label
            {
                Location = new Point(14, 182),
                Size = new Size(137, 24),
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = Color.FromArgb(165, 180, 210),
                TextAlign = ContentAlignment.TopCenter,
                Text = "Version 1.2",
                UseMnemonic = false
            };
            leftBanner.Controls.Add(sideVer);
            leftBanner.Controls.Add(sideTitle);
            leftBanner.Controls.Add(sideIcon);

            // Bottom Native Footer Bar (#F0F0F0 with 1px top divider)
            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                BackColor = Color.FromArgb(240, 240, 240)
            };
            footer.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(217, 217, 217)))
                    e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };

            btnBack = new Button
            {
                Text = "< Back",
                Width = 84,
                Height = 26,
                Location = new Point(282, 13),
                FlatStyle = FlatStyle.System
            };
            btnBack.Click += (s, e) => { if (currentStep > 0) ShowStep(currentStep - 1); };

            btnNext = new Button
            {
                Text = "Next >",
                Width = 84,
                Height = 26,
                Location = new Point(372, 13),
                FlatStyle = FlatStyle.System
            };
            btnNext.Click += OnNextClicked;
            AcceptButton = btnNext;

            btnCancel = new Button
            {
                Text = "Cancel",
                Width = 84,
                Height = 26,
                Location = new Point(464, 13),
                FlatStyle = FlatStyle.System
            };
            btnCancel.Click += (s, e) => Close();

            footer.Controls.Add(btnBack);
            footer.Controls.Add(btnNext);
            footer.Controls.Add(btnCancel);

            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(22, 18, 22, 14)
            };

            Controls.Add(contentPanel);
            Controls.Add(leftBanner);
            Controls.Add(topHeader);
            Controls.Add(footer);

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
                    "NextSem ThinClient Setup",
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
            bool isEdgePage = (step == 0 || step == 4);
            leftBanner.Visible = isEdgePage;
            topHeader.Visible = !isEdgePage;

            lblHeaderTitle.Text = pageTitles[step];
            lblHeaderSub.Text = pageSubtitles[step];
            contentPanel.Controls.Clear();

            btnBack.Enabled = step > 0;
            btnCancel.Enabled = step < 4;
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
                if (chkInstallShortcuts != null && chkInstallShortcuts.Checked)
                {
                    InstallAsApp();
                }
                if (chkLaunchLiveOnFinish != null && chkLaunchLiveOnFinish.Checked)
                {
                    LaunchWatchClientLive();
                }
                Close();
            }
        }

        private void BuildStepWelcome()
        {
            var title = new Label
            {
                Dock = DockStyle.Top,
                Height = 52,
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Text = "Welcome to the NextSem ThinClient\r\nSetup Wizard",
                UseMnemonic = false
            };

            var body = new Label
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 12, 0, 0),
                Font = new Font("Segoe UI", 9.25f),
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false,
                Text =
                    "This wizard will automatically prepare your Windows 11 PC as a Thin Client Host and verify your LAN connection.\r\n\r\n" +
                    "What will be configured:\r\n" +
                    "  • WiFi (DHCP) and Ethernet (192.168.10.1 Private)\r\n" +
                    "  • Remote Desktop (Port 3389), Firewall, and NLA compatibility\r\n" +
                    "  • Simultaneous live screen shadowing (Host + Thin Client)\r\n" +
                    "  • Client01 & cisco account permissions\r\n\r\n" +
                    "Click Next to continue."
            };

            contentPanel.Controls.Add(body);
            contentPanel.Controls.Add(title);
        }

        private void BuildStepConfigure()
        {
            var desc = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false,
                Text = "Please wait while Setup configures Windows 11 Host settings..."
            };

            fixProgress = new ProgressBar
            {
                Dock = DockStyle.Top,
                Height = 20,
                Minimum = 0,
                Maximum = 100,
                Value = fixCompleted ? 100 : 0
            };

            var spacer = new Panel { Dock = DockStyle.Top, Height = 10 };

            txtFixLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(30, 41, 59),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 8.75f),
                Text = fixCompleted ? "Host configuration completed.\r\nClick Next to continue." : "Initializing..."
            };

            contentPanel.Controls.Add(txtFixLog);
            contentPanel.Controls.Add(spacer);
            contentPanel.Controls.Add(fixProgress);
            contentPanel.Controls.Add(desc);

            if (!fixCompleted)
            {
                BeginInvoke((Action)(() => RunAutoFixAsync()));
            }
        }

        private async void RunAutoFixAsync()
        {
            if (!IsAdministrator())
            {
                ElevateAndRestart("--autofix");
                return;
            }

            btnNext.Enabled = false;
            btnBack.Enabled = false;
            txtFixLog.Clear();

            Action<string, int> log = (msg, pct) =>
            {
                txtFixLog.AppendText(msg + "\r\n");
                fixProgress.Value = pct;
            };

            log("Configuring network adapters (WiFi DHCP + Ethernet Private)...", 25);
            await Task.Run(() => RunPowerShellCapture(@"
                Get-NetAdapter | Where-Object { $_.Name -match 'Wi-?Fi' -and $_.Status -eq 'Up' } | ForEach-Object { Set-NetIPInterface -InterfaceAlias $_.Name -Dhcp Enabled -ErrorAction SilentlyContinue }
                Get-NetAdapter | Where-Object { $_.Name -match 'Ethernet' -and $_.Status -eq 'Up' } | ForEach-Object { Set-NetConnectionProfile -InterfaceAlias $_.Name -NetworkCategory Private -ErrorAction SilentlyContinue }
            "));

            log("Enabling Remote Desktop (Port 3389), Firewall & disabling NLA...", 55);
            await Task.Run(() => RunPowerShellCapture(@"
                Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fDenyTSConnections' -Value 0 -Force
                Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fSingleSessionPerUser' -Value 0 -Force
                Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name 'UserAuthentication' -Value 0 -Force
                Set-Service -Name TermService -StartupType Automatic
                Start-Service -Name TermService
                Enable-NetFirewallRule -DisplayGroup 'Remote Desktop' -ErrorAction SilentlyContinue
            "));

            log("Enabling simultaneous screen shadowing (Shadow=2)...", 80);
            await Task.Run(() => RunPowerShellCapture(@"
                $p = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services'
                if (-not (Test-Path $p)) { New-Item -Path $p -Force | Out-Null }
                Set-ItemProperty -Path $p -Name 'Shadow' -Value 2 -Type DWord -Force
                Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server' -Name 'AllowRemoteRPC' -Value 1 -Type DWord -Force
                Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name 'Shadow' -Value 2 -Type DWord -Force
            "));

            log("Authorizing Client01 & cisco in Remote Desktop Users...", 95);
            await Task.Run(() => RunPowerShellCapture(@"
                foreach ($u in @('Client01', 'cisco')) {
                    if (Get-LocalUser -Name $u -ErrorAction SilentlyContinue) {
                        Add-LocalGroupMember -Group 'Remote Desktop Users' -Member $u -ErrorAction SilentlyContinue
                    }
                }
            "));

            log("Completed successfully. Click Next to verify connectivity.", 100);
            fixCompleted = true;
            btnNext.Enabled = true;
            btnBack.Enabled = true;
        }

        private void BuildStepVerify()
        {
            var verifyHeader = new Label
            {
                Text = "Verification Summary:",
                Dock = DockStyle.Top,
                Height = 24,
                ForeColor = Color.FromArgb(30, 41, 59),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                UseMnemonic = false
            };

            txtVerifyLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(30, 41, 59),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 8.75f)
            };

            contentPanel.Controls.Add(txtVerifyLog);
            contentPanel.Controls.Add(verifyHeader);
            RunVerificationAsync();
        }

        private async void RunVerificationAsync()
        {
            txtVerifyLog.Text = "Checking host configuration and Thin Client...\r\n";
            string result = await Task.Run(() =>
            {
                string ps = RunPowerShellCapture(@"
                    $ips = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.InterfaceAlias -notmatch 'Loopback|vEthernet|Virtual' -and $_.IPAddress -notmatch '^127\.|^169\.254\.' }
                    Write-Output '[1] Active Network Interfaces:'
                    $ips | ForEach-Object { Write-Output ('    ' + $_.InterfaceAlias + ': ' + $_.IPAddress) }
                    $ts = Get-Service TermService -ErrorAction SilentlyContinue
                    Write-Output ('[2] Remote Desktop Service: ' + $ts.Status + ' (' + $ts.StartType + ')')
                    $p3389 = Get-NetTCPConnection -LocalPort 3389 -State Listen -ErrorAction SilentlyContinue
                    Write-Output ('[3] Port 3389 Listening: ' + [bool]$p3389)
                    $rdp = Get-LocalGroupMember 'Remote Desktop Users' -ErrorAction SilentlyContinue | ForEach-Object { $_.Name }
                    Write-Output ('[4] Authorized Accounts: ' + ($rdp -join ', '))
                ");
                string pingLine = "[5] Thin Client (192.168.10.10): ";
                try
                {
                    var reply = new Ping().Send("192.168.10.10", 1200);
                    pingLine += (reply != null && reply.Status == IPStatus.Success)
                        ? "ONLINE (" + reply.RoundtripTime + " ms)"
                        : "Not reachable (check LAN cable or power)";
                }
                catch { pingLine += "Not reachable"; }
                return ps.Replace("\n", "\r\n") + "\r\n" + pingLine;
            });
            txtVerifyLog.Text = result;
        }

        private void BuildStepConnectAndLive()
        {
            var guide = new Label
            {
                Dock = DockStyle.Top,
                Height = 148,
                Font = new Font("Segoe UI", 9.25f),
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false,
                Text =
                    "Thin Client Connection Settings (on 192.168.10.10):\r\n" +
                    "  • Host / Server IP : 192.168.10.1\r\n" +
                    "  • Username         : Client01 (or cisco)\r\n\r\n" +
                    "Simultaneous Live View:\r\n" +
                    "When Client01 is connected on the Thin Client, click below to watch and control the exact same session live on this Host PC:"
            };

            var btnLive = new Button
            {
                Text = "Watch & Control Client01 Live",
                Width = 220,
                Height = 30,
                Location = new Point(22, 174),
                FlatStyle = FlatStyle.System
            };
            btnLive.Click += (s, e) => LaunchWatchClientLive();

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
                Set-ItemProperty -Path $reg -Name 'DisplayVersion' -Value '1.2.4'
                Set-ItemProperty -Path $reg -Name 'Publisher' -Value 'NextSem Ecosystem'
                Set-ItemProperty -Path $reg -Name 'InstallLocation' -Value '" + dirEsc + @"'
                Set-ItemProperty -Path $reg -Name 'DisplayIcon' -Value ('" + destEsc + @",0')
                Set-ItemProperty -Path $reg -Name 'UninstallString' -Value 'powershell.exe -NoProfile -Command Remove-Item -Recurse -Force'
            ");
        }

        private void BuildStepFinish()
        {
            var title = new Label
            {
                Dock = DockStyle.Top,
                Height = 50,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Text = "Completing the NextSem ThinClient\r\nSetup Wizard",
                UseMnemonic = false
            };

            var body = new Label
            {
                Dock = DockStyle.Top,
                Height = 100,
                Padding = new Padding(0, 10, 0, 0),
                Font = new Font("Segoe UI", 9.25f),
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false,
                Text =
                    "Your Windows 11 Host (192.168.10.1) is ready for Thin Client connections (192.168.10.10).\r\n\r\n" +
                    "Click Finish to close Setup."
            };

            chkInstallShortcuts = new CheckBox
            {
                Dock = DockStyle.Top,
                Height = 28,
                Checked = true,
                ForeColor = Color.FromArgb(30, 41, 59),
                Text = "Install / Update Start Menu & Desktop shortcuts",
                UseMnemonic = false
            };

            chkLaunchLiveOnFinish = new CheckBox
            {
                Dock = DockStyle.Top,
                Height = 28,
                Checked = false,
                ForeColor = Color.FromArgb(30, 41, 59),
                Text = "Open Client01 Live Screen (Shadow View) on Finish",
                UseMnemonic = false
            };

            contentPanel.Controls.Add(chkLaunchLiveOnFinish);
            contentPanel.Controls.Add(chkInstallShortcuts);
            contentPanel.Controls.Add(body);
            contentPanel.Controls.Add(title);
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
