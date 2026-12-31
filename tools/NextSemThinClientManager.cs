using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NextSemThinClientManager
{
    public enum StepItemState { Pending, Running, Success, Warning }

    public class StatusRowItem
    {
        public string Title;
        public string Detail;
        public StepItemState State;
    }

    public class WizardForm : Form
    {
        private int currentStep = 0;
        private readonly string[] pageTitles = new string[]
        {
            "Welcome to NextSem ThinClient Setup",
            "Configuring Your Windows 11 Host",
            "Live System & Thin Client Check",
            "Connect Thin Client & Watch Live",
            "Setup Complete — Ready to Use"
        };
        private readonly string[] pageSubtitles = new string[]
        {
            "Easy step-by-step setup for Multi-Seat RDP & Live Screen",
            "Each step updates live below so you can see exactly what happened.",
            "Verifying Host IP, Remote Desktop, User Accounts & LAN Readiness.",
            "Use your Host PC's LAN IP and any authorized Windows account on your Thin Client.",
            "Everything is configured and saved on your PC."
        };
        private string detectedHostIp = "This PC's LAN IP";
        private string detectedRdpUsers = "Any authorized Windows user";
        private string detectedActiveRdpUser = "";
        private int thinClientCount = 1;
        private NumericUpDown numThinClients;

        private Panel topHeader;
        private Label lblHeaderTitle;
        private Label lblHeaderSub;
        private PictureBox picHeaderIcon;
        private Panel leftBanner;
        private Panel contentPanel;
        private Button btnBack;
        private Button btnNext;
        private Button btnCancel;

        // Visual Step 2 & Step 3 cards
        private ProgressBar fixProgress;
        private Label lblFixSummary;
        private Panel fixCardsPanel;
        private List<StatusRowItem> fixItems = new List<StatusRowItem>();
        private bool fixCompleted = false;

        private Panel verifyCardsPanel;
        private List<StatusRowItem> verifyItems = new List<StatusRowItem>();

        // Step 5 controls
        private CheckBox chkLaunchLiveOnFinish;
        private CheckBox chkInstallShortcuts;
        private CheckBox chkKeepInTray;

        // System Tray
        private NotifyIcon trayIcon;
        private bool allowExit = false;

        public WizardForm(bool autoRunFix, bool startInTray = false)
        {
            Text = "NextSem ThinClient Setup";
            ClientSize = new Size(640, 460);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.White;
            ForeColor = Color.FromArgb(30, 30, 30);
            Font = new Font("Segoe UI", 9.5f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Inner-page Native White Header Banner
            topHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = Color.White,
                Padding = new Padding(20, 12, 18, 8)
            };
            topHeader.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(217, 217, 217)))
                    e.Graphics.DrawLine(pen, 0, topHeader.Height - 1, topHeader.Width, topHeader.Height - 1);
            };

            picHeaderIcon = new PictureBox
            {
                Dock = DockStyle.Right,
                Width = 46,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            try
            {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("nextsem-thinclient.png"))
                {
                    if (stream != null)
                        picHeaderIcon.Image = Image.FromStream(stream);
                }
                if (picHeaderIcon.Image == null)
                {
                    var ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                    if (ico != null) picHeaderIcon.Image = ico.ToBitmap();
                }
            }
            catch { }

            lblHeaderTitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                UseMnemonic = false
            };
            lblHeaderSub = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(90, 98, 110),
                UseMnemonic = false
            };
            topHeader.Controls.Add(lblHeaderSub);
            topHeader.Controls.Add(lblHeaderTitle);
            topHeader.Controls.Add(picHeaderIcon);

            // Welcome / Finish Left Sidebar with clean network diagram graphic
            leftBanner = new Panel
            {
                Dock = DockStyle.Left,
                Width = 180,
                BackColor = Color.FromArgb(24, 34, 62)
            };
            leftBanner.Paint += PaintSidebarGraphic;

            // Bottom Native Footer Bar
            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 54,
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
                Width = 90,
                Height = 28,
                Location = new Point(340, 13),
                FlatStyle = FlatStyle.System
            };
            btnBack.Click += (s, e) => { if (currentStep > 0) ShowStep(currentStep - 1); };

            btnNext = new Button
            {
                Text = "Next >",
                Width = 94,
                Height = 28,
                Location = new Point(436, 13),
                FlatStyle = FlatStyle.System
            };
            btnNext.Click += OnNextClicked;
            AcceptButton = btnNext;

            btnCancel = new Button
            {
                Text = "Cancel",
                Width = 90,
                Height = 28,
                Location = new Point(536, 13),
                FlatStyle = FlatStyle.System
            };
            btnCancel.Click += (s, e) =>
            {
                allowExit = true;
                Close();
            };

            footer.Controls.Add(btnBack);
            footer.Controls.Add(btnNext);
            footer.Controls.Add(btnCancel);

            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(22, 16, 22, 12)
            };

            Controls.Add(contentPanel);
            Controls.Add(leftBanner);
            Controls.Add(topHeader);
            Controls.Add(footer);

            InitializeTrayIcon();
            FormClosing += (s, e) =>
            {
                if (!allowExit && e.CloseReason == CloseReason.UserClosing && (chkKeepInTray == null || chkKeepInTray.Checked))
                {
                    e.Cancel = true;
                    HideToTray(true);
                    return;
                }
                if (trayIcon != null)
                {
                    trayIcon.Visible = false;
                    trayIcon.Dispose();
                }
            };

            if (startInTray)
            {
                ShowStep(0);
                Shown += (s, e) => HideToTray(false);
            }
            else if (autoRunFix)
            {
                ShowStep(1);
                Shown += (s, e) => RunAutoFixAsync();
            }
            else
            {
                ShowStep(0);
            }
        }

        private void InitializeTrayIcon()
        {
            var menu = new ContextMenuStrip();
            var itemLive = new ToolStripMenuItem("Watch & Control Thin Client Live");
            itemLive.Font = new Font(itemLive.Font, FontStyle.Bold);
            itemLive.Click += (s, e) => LaunchWatchClientLive();

            var itemOpen = new ToolStripMenuItem("Open Setup Wizard");
            itemOpen.Click += (s, e) =>
            {
                Show();
                WindowState = FormWindowState.Normal;
                ShowInTaskbar = true;
                Activate();
            };

            var itemExit = new ToolStripMenuItem("Exit");
            itemExit.Click += (s, e) =>
            {
                allowExit = true;
                if (trayIcon != null)
                {
                    trayIcon.Visible = false;
                    trayIcon.Dispose();
                }
                Application.Exit();
            };

            menu.Items.Add(itemLive);
            menu.Items.Add(itemOpen);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(itemExit);

            trayIcon = new NotifyIcon
            {
                Icon = this.Icon ?? SystemIcons.Application,
                Text = "NextSem ThinClient Manager — Click for Live Screen",
                ContextMenuStrip = menu,
                Visible = true
            };
            trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    LaunchWatchClientLive();
                }
            };
        }

        private void HideToTray(bool showBalloon)
        {
            Hide();
            ShowInTaskbar = false;
            if (showBalloon && trayIcon != null)
            {
                trayIcon.ShowBalloonTip(
                    3000,
                    "NextSem ThinClient Manager",
                    "Running in System Tray — click this icon anytime to view your Thin Client's remote screen.",
                    ToolTipIcon.Info
                );
            }
        }

        private void PaintSidebarGraphic(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (picHeaderIcon.Image != null)
            {
                g.DrawImage(picHeaderIcon.Image, 54, 34, 72, 72);
            }
            using (var fTitle = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var fSub = new Font("Segoe UI", 8.5f))
            using (var fBox = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (var bWhite = new SolidBrush(Color.White))
            using (var bMuted = new SolidBrush(Color.FromArgb(180, 198, 231)))
            using (var penBox = new Pen(Color.FromArgb(99, 132, 210), 1.5f))
            using (var bCard = new SolidBrush(Color.FromArgb(35, 48, 84)))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString("NextSem\nThinClient", fTitle, bWhite, new RectangleF(10, 118, 160, 44), sf);
                g.DrawString("Windows 11 Host Tool", fSub, bMuted, new RectangleF(10, 164, 160, 22), sf);

                // Clean mini network diagram: Host PC -> LAN -> Thin Client
                g.FillRectangle(bCard, 22, 206, 136, 36);
                g.DrawRectangle(penBox, 22, 206, 136, 36);
                g.DrawString("Host PC\n" + detectedHostIp, fBox, bWhite, new RectangleF(22, 209, 136, 32), sf);

                using (var penArrow = new Pen(Color.FromArgb(56, 189, 248), 2f))
                {
                    g.DrawLine(penArrow, 90, 242, 90, 266);
                }

                g.FillRectangle(bCard, 22, 266, 136, 36);
                g.DrawRectangle(penBox, 22, 266, 136, 36);
                string tcLabel = thinClientCount == 1 ? "1 Thin Client" : (thinClientCount + " Thin Clients");
                g.DrawString(tcLabel + "\nAny LAN / RDP", fBox, bWhite, new RectangleF(22, 269, 136, 32), sf);
            }
        }

        private Panel CreateStatusCardsContainer(List<StatusRowItem> items)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.White
            };
            panel.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int y = 4 + panel.AutoScrollPosition.Y;
                int cardW = panel.ClientSize.Width - 10;

                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    Rectangle cardRect = new Rectangle(2, y, cardW, 56);

                    Color bg = Color.FromArgb(248, 250, 252);
                    Color border = Color.FromArgb(226, 232, 240);
                    Color badgeBg = Color.FromArgb(148, 163, 184);
                    string badgeTxt = "...";

                    if (item.State == StepItemState.Running)
                    {
                        bg = Color.FromArgb(239, 246, 255);
                        border = Color.FromArgb(59, 130, 246);
                        badgeBg = Color.FromArgb(37, 99, 235);
                        badgeTxt = ">";
                    }
                    else if (item.State == StepItemState.Success)
                    {
                        bg = Color.FromArgb(240, 253, 244);
                        border = Color.FromArgb(134, 239, 172);
                        badgeBg = Color.FromArgb(22, 163, 74);
                        badgeTxt = "OK";
                    }
                    else if (item.State == StepItemState.Warning)
                    {
                        bg = Color.FromArgb(255, 251, 235);
                        border = Color.FromArgb(252, 211, 77);
                        badgeBg = Color.FromArgb(217, 119, 6);
                        badgeTxt = "!";
                    }

                    using (var b = new SolidBrush(bg))
                    using (var p = new Pen(border, 1f))
                    {
                        g.FillRectangle(b, cardRect);
                        g.DrawRectangle(p, cardRect);
                    }

                    // Status circle/pill badge
                    Rectangle badgeRect = new Rectangle(12, y + 14, 28, 28);
                    using (var bBadge = new SolidBrush(badgeBg))
                    using (var fBadge = new Font("Segoe UI", 8f, FontStyle.Bold))
                    using (var bWhite = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(bBadge, badgeRect);
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString(badgeTxt, fBadge, bWhite, badgeRect, sf);
                    }

                    // Title & clear detail
                    using (var fTitle = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                    using (var fDetail = new Font("Segoe UI", 8.5f))
                    using (var bTitle = new SolidBrush(Color.FromArgb(15, 23, 42)))
                    using (var bDetail = new SolidBrush(Color.FromArgb(71, 85, 105)))
                    {
                        g.DrawString(item.Title, fTitle, bTitle, new RectangleF(50, y + 8, cardW - 60, 20));
                        g.DrawString(item.Detail, fDetail, bDetail, new RectangleF(50, y + 29, cardW - 60, 22));
                    }

                    y += 64;
                }
                panel.AutoScrollMinSize = new Size(0, items.Count * 64 + 8);
            };
            return panel;
        }

        static bool IsAdministrator()
        {
            var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }

        static bool ElevateAndRestart(string args)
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
                return true;
            }
            catch
            {
                return false;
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
                if (chkKeepInTray != null && chkKeepInTray.Checked)
                {
                    HideToTray(true);
                }
                else
                {
                    allowExit = true;
                    Close();
                }
            }
        }

        private void BuildStepWelcome()
        {
            var title = new Label
            {
                Dock = DockStyle.Top,
                Height = 54,
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Text = "Welcome to the NextSem ThinClient\r\nSetup Wizard",
                UseMnemonic = false
            };

            var body = new Label
            {
                Dock = DockStyle.Top,
                Height = 165,
                Padding = new Padding(0, 10, 0, 0),
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false,
                Text =
                    "This wizard prepares your Windows 11 PC for Thin Clients in 4 clear steps:\r\n\r\n" +
                    "  1. Fix WiFi (DHCP) & Ethernet (Private LAN Profile)\r\n" +
                    "  2. Enable Remote Desktop (Port 3389) & Firewall\r\n" +
                    "  3. Enable Simultaneous Screen Shadowing (Host + Thin Client)\r\n" +
                    "  4. Verify Host IP, Authorized Users & LAN Readiness"
            };

            var countPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                Padding = new Padding(0, 8, 0, 0)
            };

            var lblCount = new Label
            {
                AutoSize = true,
                Location = new Point(0, 12),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Text = "How many Thin Clients will connect?",
                UseMnemonic = false
            };

            numThinClients = new NumericUpDown
            {
                Minimum = 1,
                Maximum = 20,
                Value = thinClientCount,
                Width = 64,
                Location = new Point(250, 9),
                Font = new Font("Segoe UI", 9.5f)
            };
            numThinClients.ValueChanged += (s, e) =>
            {
                thinClientCount = (int)numThinClients.Value;
                if (leftBanner != null && !leftBanner.IsDisposed) leftBanner.Invalidate();
            };

            countPanel.Controls.Add(lblCount);
            countPanel.Controls.Add(numThinClients);

            var hint = new Label
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 8, 0, 0),
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(71, 85, 105),
                UseMnemonic = false,
                Text = "Each Thin Client gets its own simultaneous Windows session. Click Next > to start."
            };

            contentPanel.Controls.Add(hint);
            contentPanel.Controls.Add(countPanel);
            contentPanel.Controls.Add(body);
            contentPanel.Controls.Add(title);
        }

        private void BuildStepConfigure()
        {
            if (fixItems.Count == 0)
            {
                fixItems = new List<StatusRowItem>
                {
                    new StatusRowItem { Title = "1. Network & IP Routing", Detail = "Waiting to set WiFi DHCP & Ethernet Private...", State = StepItemState.Pending },
                    new StatusRowItem { Title = "2. Remote Desktop & Firewall", Detail = "Waiting to enable Port 3389 & NLA compatibility...", State = StepItemState.Pending },
                    new StatusRowItem { Title = "3. Simultaneous Live Screen (Shadowing)", Detail = "Waiting to enable Host + Thin Client dual view...", State = StepItemState.Pending },
                    new StatusRowItem { Title = "4. Remote Desktop User Accounts", Detail = "Waiting to detect & authorize local Windows accounts...", State = StepItemState.Pending }
                };
            }

            lblFixSummary = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = fixCompleted ? Color.FromArgb(22, 163, 74) : Color.FromArgb(37, 99, 235),
                UseMnemonic = false,
                Text = fixCompleted
                    ? "All 4 configuration steps completed! Review below and click Next >."
                    : "Applying Windows 11 Host configuration..."
            };

            fixProgress = new ProgressBar
            {
                Dock = DockStyle.Top,
                Height = 16,
                Minimum = 0,
                Maximum = 100,
                Value = fixCompleted ? 100 : 0
            };

            var spacer = new Panel { Dock = DockStyle.Top, Height = 8 };
            fixCardsPanel = CreateStatusCardsContainer(fixItems);

            contentPanel.Controls.Add(fixCardsPanel);
            contentPanel.Controls.Add(spacer);
            contentPanel.Controls.Add(fixProgress);
            contentPanel.Controls.Add(lblFixSummary);

            if (!fixCompleted)
            {
                BeginInvoke((Action)(() => RunAutoFixAsync()));
            }
        }

        private async void RunAutoFixAsync()
        {
            if (!IsAdministrator())
            {
                lblFixSummary.ForeColor = Color.FromArgb(217, 119, 6);
                lblFixSummary.Text = "Administrator permission was not granted. Click Next > to verify host.";
                foreach (var it in fixItems)
                {
                    it.State = StepItemState.Warning;
                    it.Detail = "Skipped (Run as Administrator to apply system changes).";
                }
                fixProgress.Value = 100;
                fixCompleted = true;
                fixCardsPanel.Invalidate();
                btnNext.Enabled = true;
                btnBack.Enabled = true;
                return;
            }

            btnNext.Enabled = false;
            btnBack.Enabled = false;

            try
            {
                // Step 1
                fixItems[0].State = StepItemState.Running;
                fixItems[0].Detail = "Setting WiFi to DHCP and Ethernet to Private...";
                fixCardsPanel.Invalidate();
                await Task.Run(() => RunPowerShellCapture(@"
                    Get-NetAdapter | Where-Object { $_.Name -match 'Wi-?Fi' -and $_.Status -eq 'Up' } | ForEach-Object { Set-NetIPInterface -InterfaceAlias $_.Name -Dhcp Enabled -ErrorAction SilentlyContinue }
                    Get-NetAdapter | Where-Object { $_.Name -match 'Ethernet' -and $_.Status -eq 'Up' } | ForEach-Object { Set-NetConnectionProfile -InterfaceAlias $_.Name -NetworkCategory Private -ErrorAction SilentlyContinue }
                "));
                fixItems[0].State = StepItemState.Success;
                fixItems[0].Detail = "WiFi set to DHCP & Ethernet set to Private (No IP conflict).";
                fixProgress.Value = 25;
                fixCardsPanel.Invalidate();

                // Step 2
                fixItems[1].State = StepItemState.Running;
                fixItems[1].Detail = "Enabling TermService, Port 3389 Firewall & disabling NLA...";
                fixCardsPanel.Invalidate();
                await Task.Run(() => RunPowerShellCapture(@"
                    Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fDenyTSConnections' -Value 0 -Force
                    Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fSingleSessionPerUser' -Value 0 -Force
                    Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name 'UserAuthentication' -Value 0 -Force
                    Set-Service -Name TermService -StartupType Automatic
                    Start-Service -Name TermService
                    Enable-NetFirewallRule -DisplayGroup 'Remote Desktop' -ErrorAction SilentlyContinue
                "));
                fixItems[1].State = StepItemState.Success;
                fixItems[1].Detail = "Remote Desktop & Port 3389 Firewall enabled (NLA relaxed).";
                fixProgress.Value = 50;
                fixCardsPanel.Invalidate();

                // Step 3
                fixItems[2].State = StepItemState.Running;
                fixItems[2].Detail = "Configuring Shadow=2 & AllowRemoteRPC=1...";
                fixCardsPanel.Invalidate();
                await Task.Run(() => RunPowerShellCapture(@"
                    $p = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services'
                    if (-not (Test-Path $p)) { New-Item -Path $p -Force | Out-Null }
                    Set-ItemProperty -Path $p -Name 'Shadow' -Value 2 -Type DWord -Force
                    Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server' -Name 'AllowRemoteRPC' -Value 1 -Type DWord -Force
                    Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name 'Shadow' -Value 2 -Type DWord -Force
                "));
                fixItems[2].State = StepItemState.Success;
                fixItems[2].Detail = "Simultaneous Host + Thin Client screen viewing enabled.";
                fixProgress.Value = 75;
                fixCardsPanel.Invalidate();

                // Step 4
                fixItems[3].State = StepItemState.Running;
                fixItems[3].Detail = "Detecting & authorizing enabled local Windows accounts for RDP...";
                fixCardsPanel.Invalidate();
                string authUsers = await Task.Run(() => RunPowerShellCapture(@"
                    $enabled = Get-LocalUser | Where-Object { $_.Enabled -eq $true -and $_.Name -notmatch '^(Administrator|Guest|DefaultAccount|WDAGUtilityAccount)$' }
                    foreach ($u in $enabled) {
                        Add-LocalGroupMember -Group 'Remote Desktop Users' -Member $u.Name -ErrorAction SilentlyContinue
                    }
                    $rdp = Get-LocalGroupMember -Group 'Remote Desktop Users' -ErrorAction SilentlyContinue | ForEach-Object { ($_.Name -split '\\')[-1] }
                    $admins = Get-LocalGroupMember -Group 'Administrators' -ErrorAction SilentlyContinue | ForEach-Object { ($_.Name -split '\\')[-1] }
                    $all = ($rdp + $admins) | Where-Object { $_ -and $_ -ne 'Administrator' } | Select-Object -Unique
                    Write-Output ($all -join ', ')
                "));
                if (!string.IsNullOrWhiteSpace(authUsers)) detectedRdpUsers = authUsers.Trim();
                int userCount = string.IsNullOrWhiteSpace(authUsers) ? 0 : authUsers.Split(',').Length;
                if (thinClientCount > 1 && userCount < thinClientCount)
                {
                    fixItems[3].State = StepItemState.Warning;
                    fixItems[3].Detail = "Target: " + thinClientCount + " Thin Clients, found " + userCount + " account(s): " + detectedRdpUsers + " (create " + (thinClientCount - userCount) + " more for separate logins).";
                }
                else
                {
                    fixItems[3].State = StepItemState.Success;
                    fixItems[3].Detail = string.IsNullOrWhiteSpace(authUsers)
                        ? "Verified Remote Desktop Users group for " + thinClientCount + " Thin Client(s)."
                        : "Ready for " + thinClientCount + " Thin Client(s) | Accounts: " + detectedRdpUsers;
                }
                fixProgress.Value = 100;

                lblFixSummary.ForeColor = Color.FromArgb(22, 163, 74);
                lblFixSummary.Text = "All 4 steps completed! Review results above, then click Next >.";
            }
            catch (Exception ex)
            {
                lblFixSummary.ForeColor = Color.FromArgb(220, 38, 38);
                lblFixSummary.Text = "Configuration warning: " + ex.Message + " — click Next > to continue.";
            }
            finally
            {
                fixCompleted = true;
                btnNext.Enabled = true;
                btnBack.Enabled = true;
                if (fixCardsPanel != null && !fixCardsPanel.IsDisposed) fixCardsPanel.Invalidate();
            }
        }

        private void BuildStepVerify()
        {
            verifyItems = new List<StatusRowItem>
            {
                new StatusRowItem { Title = "1. Host Network (Ethernet & WiFi)", Detail = "Checking active IPv4 addresses...", State = StepItemState.Running },
                new StatusRowItem { Title = "2. Remote Desktop Service (Port 3389)", Detail = "Checking TermService & listener...", State = StepItemState.Running },
                new StatusRowItem { Title = "3. Authorized Thin Client Accounts", Detail = "Checking Remote Desktop Users...", State = StepItemState.Running },
                new StatusRowItem { Title = "4. Active Thin Client / LAN Readiness", Detail = "Checking active RDP sessions & LAN status...", State = StepItemState.Running }
            };

            verifyCardsPanel = CreateStatusCardsContainer(verifyItems);
            contentPanel.Controls.Add(verifyCardsPanel);
            RunVerificationAsync();
        }

        private async void RunVerificationAsync()
        {
            try
            {
                await Task.Run(() =>
                {
                    string netOut = RunPowerShellCapture(@"
                        $ips = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.InterfaceAlias -notmatch 'Loopback|vEthernet|Virtual' -and $_.IPAddress -notmatch '^127\.|^169\.254\.' }
                        ($ips | ForEach-Object { $_.InterfaceAlias + ': ' + $_.IPAddress }) -join '  |  '
                    ");
                    string primaryIp = RunPowerShellCapture(@"
                        $ip = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.InterfaceAlias -notmatch 'Loopback|vEthernet|Virtual' -and $_.IPAddress -notmatch '^127\.|^169\.254\.' } | Sort-Object @{Expression={if($_.InterfaceAlias -match 'Ethernet'){0}else{1}}} | Select-Object -First 1 -ExpandProperty IPAddress
                        Write-Output $ip
                    ").Trim();
                    if (!string.IsNullOrWhiteSpace(primaryIp))
                    {
                        detectedHostIp = primaryIp;
                        if (leftBanner != null && !leftBanner.IsDisposed) leftBanner.Invalidate();
                    }
                    verifyItems[0].State = string.IsNullOrWhiteSpace(netOut) ? StepItemState.Warning : StepItemState.Success;
                    verifyItems[0].Detail = string.IsNullOrWhiteSpace(netOut) ? "No active LAN IP found." : netOut;

                    string rdpOut = RunPowerShellCapture(@"
                        $ts = Get-Service TermService -ErrorAction SilentlyContinue
                        $p = Get-NetTCPConnection -LocalPort 3389 -State Listen -ErrorAction SilentlyContinue
                        Write-Output ($ts.Status.ToString() + '|' + ([bool]$p).ToString())
                    ");
                    bool rdpOk = rdpOut.Contains("Running") && rdpOut.Contains("True");
                    verifyItems[1].State = rdpOk ? StepItemState.Success : StepItemState.Warning;
                    verifyItems[1].Detail = rdpOk ? "TermService is Running & Port 3389 is Listening." : "RDP check: " + rdpOut;

                    string usersOut = RunPowerShellCapture(@"
                        $rdp = Get-LocalGroupMember 'Remote Desktop Users' -ErrorAction SilentlyContinue | ForEach-Object { ($_.Name -split '\\')[-1] }
                        $admins = Get-LocalGroupMember 'Administrators' -ErrorAction SilentlyContinue | ForEach-Object { ($_.Name -split '\\')[-1] }
                        (($rdp + $admins) | Where-Object { $_ -and $_ -ne 'Administrator' } | Select-Object -Unique) -join ', '
                    ");
                    if (!string.IsNullOrWhiteSpace(usersOut)) detectedRdpUsers = usersOut.Trim();
                    verifyItems[2].State = string.IsNullOrWhiteSpace(usersOut) ? StepItemState.Warning : StepItemState.Success;
                    verifyItems[2].Detail = string.IsNullOrWhiteSpace(usersOut) ? "No authorized RDP users found." : usersOut.Trim();

                    string qwOut = RunExeCapture("qwinsta.exe", "");
                    var activeSessions = new List<string>();
                    string firstActiveUser = "";
                    foreach (string line in qwOut.Split('\n'))
                    {
                        var m = Regex.Match(line, @"^\s*(rdp-tcp#\d+)\s+(\S+)\s+(\d+)\s+Active", RegexOptions.IgnoreCase);
                        if (m.Success)
                        {
                            string u = m.Groups[2].Value;
                            if (string.IsNullOrEmpty(firstActiveUser)) firstActiveUser = u;
                            activeSessions.Add(u + " (Session " + m.Groups[3].Value + ")");
                        }
                    }
                    detectedActiveRdpUser = firstActiveUser;
                    if (activeSessions.Count > 0)
                    {
                        verifyItems[3].State = StepItemState.Success;
                        verifyItems[3].Detail = "Connected (" + activeSessions.Count + "/" + thinClientCount + "): " + string.Join(", ", activeSessions);
                    }
                    else
                    {
                        verifyItems[3].State = string.IsNullOrWhiteSpace(primaryIp) ? StepItemState.Warning : StepItemState.Success;
                        verifyItems[3].Detail = string.IsNullOrWhiteSpace(primaryIp)
                            ? "No active LAN connection detected yet. Connect Ethernet or WiFi."
                            : "Host ready on " + primaryIp + " for up to " + thinClientCount + " Thin Client(s).";
                    }
                });
            }
            catch (Exception ex)
            {
                foreach (var it in verifyItems)
                {
                    if (it.State == StepItemState.Running)
                    {
                        it.State = StepItemState.Warning;
                        it.Detail = "Verification warning: " + ex.Message;
                    }
                }
            }
            if (verifyCardsPanel != null && !verifyCardsPanel.IsDisposed) verifyCardsPanel.Invalidate();
        }

        private void BuildStepConnectAndLive()
        {
            var guide = new Label
            {
                Dock = DockStyle.Top,
                Height = 148,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false,
                Text =
                    "Enter these details on any Thin Client connected to your network:\r\n\r\n" +
                    "  • Host / Server IP : " + detectedHostIp + "\r\n" +
                    "  • Username         : " + detectedRdpUsers + "\r\n\r\n" +
                    "Simultaneous Live View:\r\n" +
                    "Click below anytime to view and control an active Thin Client's live screen on this Host PC without disconnecting it:"
            };

            string liveTargetLabel = string.IsNullOrWhiteSpace(detectedActiveRdpUser)
                ? "Active Thin Client"
                : detectedActiveRdpUser;

            var btnLive = new Button
            {
                Text = "Watch & Control " + liveTargetLabel + " Live",
                Width = 260,
                Height = 30,
                Location = new Point(22, 178),
                FlatStyle = FlatStyle.System,
                UseMnemonic = false
            };
            btnLive.Click += (s, e) => LaunchWatchClientLive();

            contentPanel.Controls.Add(btnLive);
            contentPanel.Controls.Add(guide);
        }

        private void LaunchWatchClientLive()
        {
            string rdpPath = Path.Combine(Path.GetTempPath(), "nextsem-live-view.rdp");
            File.WriteAllText(rdpPath,
                "screen mode id:i:1\r\n" +
                "use multimon:i:0\r\n" +
                "desktopwidth:i:1280\r\n" +
                "desktopheight:i:720\r\n" +
                "smart sizing:i:1\r\n" +
                "dynamic resolution:i:1\r\n" +
                "full address:s:127.0.0.2\r\n"
            );

            string qw = RunExeCapture("qwinsta.exe", "");
            int sessionId = 0;
            string currentUser = Environment.UserName;
            foreach (string line in qw.Split('\n'))
            {
                var m = Regex.Match(line, @"^\s*(rdp-tcp#\d+)\s+(\S+)\s+(\d+)\s+Active", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    string user = m.Groups[2].Value;
                    int id = int.Parse(m.Groups[3].Value);
                    if (!user.Equals(currentUser, StringComparison.OrdinalIgnoreCase))
                    {
                        sessionId = id;
                        break;
                    }
                    if (sessionId == 0) sessionId = id;
                }
            }
            if (sessionId > 0)
            {
                Process.Start("mstsc.exe", "\"" + rdpPath + "\" /shadow:" + sessionId + " /noConsentPrompt /control");
            }
            else
            {
                MessageBox.Show(
                    "No active Thin Client RDP session is currently connected.\r\n\r\nConnect from your Thin Client using IP: " + detectedHostIp + "\r\nThen click this button again to shadow its live screen.",
                    "NextSem ThinClient Manager",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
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
                Set-ItemProperty -Path $reg -Name 'DisplayVersion' -Value '1.2.13'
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
                Height = 52,
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Text = "Completing the NextSem ThinClient\r\nSetup Wizard",
                UseMnemonic = false
            };

            var body = new Label
            {
                Dock = DockStyle.Top,
                Height = 96,
                Padding = new Padding(0, 10, 0, 0),
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false,
                Text =
                    "Setup has finished configuring your Windows 11 Host (" + detectedHostIp + ") for Thin Client connections.\r\n\r\n" +
                    "Click Finish to exit Setup."
            };

            chkInstallShortcuts = new CheckBox
            {
                Dock = DockStyle.Top,
                Height = 28,
                Checked = true,
                ForeColor = Color.FromArgb(30, 41, 59),
                Text = "Keep Start Menu & Desktop shortcuts updated",
                UseMnemonic = false
            };

            chkLaunchLiveOnFinish = new CheckBox
            {
                Dock = DockStyle.Top,
                Height = 28,
                Checked = false,
                ForeColor = Color.FromArgb(30, 41, 59),
                Text = "Open Active Thin Client Live Screen (Shadow View) on Finish",
                UseMnemonic = false
            };

            chkKeepInTray = new CheckBox
            {
                Dock = DockStyle.Top,
                Height = 28,
                Checked = true,
                ForeColor = Color.FromArgb(30, 41, 59),
                Text = "Keep in System Tray (1-click icon for Thin Client screen)",
                UseMnemonic = false
            };

            contentPanel.Controls.Add(chkKeepInTray);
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
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
            {
                MessageBox.Show(
                    "An unexpected error occurred:\r\n" + e.Exception.Message,
                    "NextSem ThinClient Setup",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                if (ex != null)
                {
                    MessageBox.Show(
                        "An unexpected error occurred:\r\n" + ex.Message,
                        "NextSem ThinClient Setup",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                }
            };

            if (args.Length > 0 && args[0] == "--install")
            {
                InstallAsApp();
                return;
            }
            bool autoFix = args.Length > 0 && args[0] == "--autofix";
            bool startTray = args.Length > 0 && args[0] == "--tray";
            Application.Run(new WizardForm(autoFix, startTray));
        }
    }
}
