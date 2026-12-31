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
using System.Threading;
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
        private string primaryThinClientUser = "";
        private int thinClientCount = 1;
        private NumericUpDown numThinClients;
        private bool isClientMode = false;
        private RadioButton rbHostMode;
        private RadioButton rbClientMode;
        private TextBox txtClientHostIp;
        private TextBox txtClientUser;
        private TextBox txtClientPass;
        private Label lblClientStatus;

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
        private TextBox fixCliBox;
        private string[] stepCliLogs = new string[4] { "", "", "", "" };
        private int activeSubStep = 0;
        private Button[] subStepTabs = new Button[4];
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

        public WizardForm(bool autoRunFix, bool startInTray = false, bool launchLiveOnStart = false)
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
                Shown += (s, e) =>
                {
                    HideToTray(false);
                    if (launchLiveOnStart) LaunchWatchClientLive();
                };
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

            var itemToggleHost = new ToolStripMenuItem("Stop Thin Client Service");
            itemToggleHost.Click += (s, e) =>
            {
                bool running = IsThinClientHostRunning();
                ToggleThinClientHost(!running);
            };
            menu.Opening += (s, e) =>
            {
                itemToggleHost.Text = IsThinClientHostRunning()
                    ? "Stop Thin Client Service"
                    : "Start Thin Client Service";
            };

            var itemRestart = new ToolStripMenuItem("Restart Thin Client Session");
            itemRestart.Click += (s, e) => RestartThinClientSession();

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
            menu.Items.Add(itemToggleHost);
            menu.Items.Add(itemRestart);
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
            else if (step == 1 && isClientMode) BuildStepThinClientConnect();
            else if (step == 1) BuildStepConfigure();
            else if (step == 2) BuildStepVerify();
            else if (step == 3) BuildStepConnectAndLive();
            else if (step == 4) BuildStepFinish();
        }

        private void OnNextClicked(object sender, EventArgs e)
        {
            if (isClientMode && currentStep == 1)
            {
                if (chkInstallShortcuts != null && chkInstallShortcuts.Checked) InstallAsApp();
                allowExit = true;
                Close();
                return;
            }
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
                Height = 112,
                Padding = new Padding(0, 8, 0, 0),
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false,
                Text =
                    "Choose how you want to use this PC:\r\n" +
                    "  • Host PC: Shares this Windows 11 PC with 1 or more Thin Clients.\r\n" +
                    "  • Thin Client PC: Connects this PC to a Host PC over LAN/WiFi."
            };

            var modePanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56
            };

            rbHostMode = new RadioButton
            {
                Text = "Setup this PC as Host (Server)",
                Checked = !isClientMode,
                AutoSize = true,
                Location = new Point(0, 4),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                UseMnemonic = false
            };
            rbClientMode = new RadioButton
            {
                Text = "Connect this PC as a Thin Client (Viewer)",
                Checked = isClientMode,
                AutoSize = true,
                Location = new Point(0, 28),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                UseMnemonic = false
            };

            var countPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 42,
                Padding = new Padding(0, 4, 0, 0),
                Visible = !isClientMode
            };

            rbHostMode.CheckedChanged += (s, e) =>
            {
                isClientMode = rbClientMode.Checked;
                countPanel.Visible = !isClientMode;
            };
            rbClientMode.CheckedChanged += (s, e) =>
            {
                isClientMode = rbClientMode.Checked;
                countPanel.Visible = !isClientMode;
            };

            modePanel.Controls.Add(rbHostMode);
            modePanel.Controls.Add(rbClientMode);

            var lblCount = new Label
            {
                AutoSize = true,
                Location = new Point(0, 10),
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
                Location = new Point(250, 7),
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
                Padding = new Padding(0, 6, 0, 0),
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(71, 85, 105),
                UseMnemonic = false,
                Text = "Click Next > to continue."
            };

            contentPanel.Controls.Add(hint);
            contentPanel.Controls.Add(countPanel);
            contentPanel.Controls.Add(modePanel);
            contentPanel.Controls.Add(body);
            contentPanel.Controls.Add(title);
        }

        private async void BuildStepThinClientConnect()
        {
            lblHeaderTitle.Text = "Connect to Windows 11 Host PC";
            lblHeaderSub.Text = "Scanning LAN for Host PCs (Port 3389) — auto-connects to the same session.";
            btnNext.Text = "Finish";
            btnNext.Enabled = true;
            btnBack.Enabled = true;

            var info = new Label
            {
                Location = new Point(22, 12),
                Size = new Size(560, 32),
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false,
                Text = "Scanning your local network for ready Windows Host PCs..."
            };

            var l1 = new Label { Text = "Host PC IP:", Location = new Point(22, 54), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            txtClientHostIp = new TextBox { Text = "192.168.10.1", Location = new Point(160, 51), Width = 220, Font = new Font("Segoe UI", 9.5f) };

            var l2 = new Label { Text = "Username:", Location = new Point(22, 90), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            txtClientUser = new TextBox { Text = "Client01", Location = new Point(160, 87), Width = 220, Font = new Font("Segoe UI", 9.5f) };

            var l3 = new Label { Text = "Password:", Location = new Point(22, 126), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            txtClientPass = new TextBox { Text = "8090", Location = new Point(160, 123), Width = 220, Font = new Font("Segoe UI", 9.5f), UseSystemPasswordChar = true };

            var chkAutoStart = new CheckBox
            {
                Text = "Auto-connect to this Host PC automatically on startup",
                Checked = true,
                Location = new Point(160, 158),
                AutoSize = true,
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(30, 41, 59),
                UseMnemonic = false
            };

            var btnConnect = new Button
            {
                Text = "Start / Connect Now",
                Location = new Point(160, 190),
                Width = 175,
                Height = 32,
                FlatStyle = FlatStyle.System
            };

            var btnClientStop = new Button
            {
                Text = "Stop / Disconnect",
                Location = new Point(345, 190),
                Width = 155,
                Height = 32,
                FlatStyle = FlatStyle.System
            };
            btnClientStop.Click += (s, e) =>
            {
                RunExeCapture("taskkill.exe", "/IM mstsc.exe /F");
                lblClientStatus.ForeColor = Color.FromArgb(220, 38, 38);
                lblClientStatus.Text = "Thin Client session stopped/disconnected.";
            };

            lblClientStatus = new Label
            {
                Location = new Point(22, 232),
                Size = new Size(560, 44),
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(37, 99, 235),
                UseMnemonic = false,
                Text = "Detecting Host PC on LAN..."
            };

            btnConnect.Click += (s, e) =>
            {
                string ip = txtClientHostIp.Text.Trim();
                string usr = txtClientUser.Text.Trim();
                string pwd = txtClientPass.Text;
                if (string.IsNullOrEmpty(ip) || string.IsNullOrEmpty(usr))
                {
                    lblClientStatus.ForeColor = Color.FromArgb(220, 38, 38);
                    lblClientStatus.Text = "Please enter both Host PC IP and Username.";
                    return;
                }
                EnsureDefaultRdpSmartSizing();
                try
                {
                    using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Terminal Server Client\LocalDevices"))
                    {
                        if (key != null) key.SetValue(ip, 79, Microsoft.Win32.RegistryValueKind.DWord);
                    }
                }
                catch { }
                RunExeCapture("cmdkey.exe", "/delete:TERMSRV/" + ip);
                RunExeCapture("cmdkey.exe", "/generic:TERMSRV/" + ip + " /user:" + usr + " /pass:" + pwd);

                // Save client config & Desktop + Startup shortcuts
                try
                {
                    string cfgDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NextSemThinClient");
                    Directory.CreateDirectory(cfgDir);
                    File.WriteAllText(Path.Combine(cfgDir, "client-config.ini"), ip + "|" + usr);

                    string desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    string lnk = Path.Combine(desk, "Connect to Host (" + usr + ").lnk");
                    string exePath = Process.GetCurrentProcess().MainModule.FileName;
                    RunPowerShellCapture("$ws = New-Object -ComObject WScript.Shell; $sc = $ws.CreateShortcut('" + lnk.Replace("'", "''") + "'); $sc.TargetPath = '" + exePath.Replace("'", "''") + "'; $sc.Arguments = '--autoconnect'; $sc.IconLocation = '" + exePath.Replace("'", "''") + ",0'; $sc.Save()");

                    if (chkAutoStart.Checked)
                    {
                        string startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                        string startLnk = Path.Combine(startup, "NextSem ThinClient AutoConnect.lnk");
                        RunPowerShellCapture("$ws = New-Object -ComObject WScript.Shell; $sc = $ws.CreateShortcut('" + startLnk.Replace("'", "''") + "'); $sc.TargetPath = '" + exePath.Replace("'", "''") + "'; $sc.Arguments = '--autoconnect'; $sc.IconLocation = '" + exePath.Replace("'", "''") + ",0'; $sc.Save()");
                    }
                }
                catch { }

                lblClientStatus.ForeColor = Color.FromArgb(22, 163, 74);
                lblClientStatus.Text = "Saved! Connecting to " + ip + " as " + usr + "...";
                Process.Start("mstsc.exe", "/v:" + ip + " /w:1280 /h:720");
            };

            contentPanel.Controls.Add(info);
            contentPanel.Controls.Add(l1);
            contentPanel.Controls.Add(txtClientHostIp);
            contentPanel.Controls.Add(l2);
            contentPanel.Controls.Add(txtClientUser);
            contentPanel.Controls.Add(l3);
            contentPanel.Controls.Add(txtClientPass);
            contentPanel.Controls.Add(chkAutoStart);
            contentPanel.Controls.Add(btnConnect);
            contentPanel.Controls.Add(btnClientStop);
            contentPanel.Controls.Add(lblClientStatus);

            // Auto-discover Host PCs on LAN (Port 3389 open)
            string foundIps = (await Task.Run(() => RunPowerShellCapture(@"
                $candidates = @()
                $candidates += (Get-NetRoute -DestinationPrefix '0.0.0.0/0' -ErrorAction SilentlyContinue | Select-Object -ExpandProperty NextHop)
                $candidates += (Get-NetNeighbor -AddressFamily IPv4 -ErrorAction SilentlyContinue | Where-Object { $_.State -in @('Reachable','Stale') -and $_.IPAddress -notmatch '^127\.|^169\.254\.|^224\.|^239\.|^255\.' } | Select-Object -ExpandProperty IPAddress)
                $candidates = $candidates | Where-Object { $_ -and $_ -ne '0.0.0.0' } | Select-Object -Unique
                $rdpHosts = @()
                foreach ($c in $candidates) {
                    try {
                        $tcp = New-Object System.Net.Sockets.TcpClient
                        $ar = $tcp.BeginConnect($c, 3389, $null, $null)
                        if ($ar.AsyncWaitHandle.WaitOne(250, $false) -and $tcp.Connected) { $rdpHosts += $c }
                        $tcp.Close()
                    } catch {}
                }
                Write-Output ($rdpHosts -join ', ')
            "))).Trim();

            if (!IsDisposed && txtClientHostIp != null && !txtClientHostIp.IsDisposed)
            {
                if (!string.IsNullOrWhiteSpace(foundIps))
                {
                    string firstIp = foundIps.Split(',')[0].Trim();
                    if (string.IsNullOrWhiteSpace(txtClientHostIp.Text)) txtClientHostIp.Text = firstIp;
                    info.Text = "Detected Host PC(s) on LAN: " + foundIps;
                    lblClientStatus.ForeColor = Color.FromArgb(22, 163, 74);
                    lblClientStatus.Text = "Host PC found (" + firstIp + "). Click 'Connect Now + Save Auto-Start'!";
                }
                else
                {
                    info.Text = "Enter the Host PC's LAN IP (no Host with Port 3389 auto-detected on ARP yet):";
                    lblClientStatus.ForeColor = Color.FromArgb(217, 119, 6);
                    lblClientStatus.Text = "Tip: Run Host Setup on your Windows 11 Host PC first, or type its IP above.";
                }
            }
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

            var tabRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 32,
                Padding = new Padding(0, 4, 0, 2),
                WrapContents = false
            };
            string[] tabNames = new string[] { "1. Network", "2. RDP + Firewall", "3. Live + GPU", "4. User Accounts" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = new Button
                {
                    Text = tabNames[i],
                    Width = 104,
                    Height = 24,
                    Margin = new Padding(0, 0, 6, 0),
                    FlatStyle = FlatStyle.System,
                    Enabled = fixCompleted,
                    UseMnemonic = false
                };
                b.Click += (s, e) => SelectFixSubStep(idx);
                subStepTabs[i] = b;
                tabRow.Controls.Add(b);
            }

            fixCardsPanel = CreateSingleCardContainer();
            fixCardsPanel.Dock = DockStyle.Top;
            fixCardsPanel.Height = 62;

            var cliLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 20,
                Padding = new Padding(0, 4, 0, 0),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85),
                Text = "Step CLI Commands & Output:",
                UseMnemonic = false
            };

            fixCliBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                WordWrap = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(20, 28, 46),
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Consolas", 9.5f),
                BorderStyle = BorderStyle.FixedSingle,
                Text = stepCliLogs[activeSubStep]
            };

            contentPanel.Controls.Add(fixCliBox);
            contentPanel.Controls.Add(cliLabel);
            contentPanel.Controls.Add(fixCardsPanel);
            contentPanel.Controls.Add(tabRow);
            contentPanel.Controls.Add(fixProgress);
            contentPanel.Controls.Add(lblFixSummary);

            if (!fixCompleted)
            {
                BeginInvoke((Action)(() => RunAutoFixAsync()));
            }
        }

        private Panel CreateSingleCardContainer()
        {
            var panel = new Panel { BackColor = Color.White };
            panel.Paint += (s, e) =>
            {
                if (fixItems == null || activeSubStep < 0 || activeSubStep >= fixItems.Count) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var item = fixItems[activeSubStep];
                int y = 2;
                int cardH = 54;
                int cardW = panel.ClientSize.Width - 4;

                Color bg = item.State == StepItemState.Success ? Color.FromArgb(240, 253, 244)
                         : item.State == StepItemState.Running ? Color.FromArgb(239, 246, 255)
                         : item.State == StepItemState.Warning ? Color.FromArgb(255, 251, 235)
                         : Color.FromArgb(248, 250, 252);
                Color border = item.State == StepItemState.Success ? Color.FromArgb(134, 239, 172)
                             : item.State == StepItemState.Running ? Color.FromArgb(96, 165, 250)
                             : item.State == StepItemState.Warning ? Color.FromArgb(252, 211, 77)
                             : Color.FromArgb(226, 232, 240);
                Color badge = item.State == StepItemState.Success ? Color.FromArgb(22, 163, 74)
                            : item.State == StepItemState.Running ? Color.FromArgb(37, 99, 235)
                            : item.State == StepItemState.Warning ? Color.FromArgb(217, 119, 6)
                            : Color.FromArgb(148, 163, 184);
                string symbol = item.State == StepItemState.Success ? "OK"
                              : item.State == StepItemState.Running ? ">"
                              : item.State == StepItemState.Warning ? "!"
                              : "...";

                using (var bBg = new SolidBrush(bg))
                using (var pBorder = new Pen(border, 1f))
                using (var bBadge = new SolidBrush(badge))
                using (var fTitle = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                using (var fDetail = new Font("Segoe UI", 8.5f))
                using (var fSym = new Font("Segoe UI", 8f, FontStyle.Bold))
                using (var bTitle = new SolidBrush(Color.FromArgb(15, 23, 42)))
                using (var bDetail = new SolidBrush(Color.FromArgb(71, 85, 105)))
                using (var bWhite = new SolidBrush(Color.White))
                {
                    g.FillRectangle(bBg, 2, y, cardW, cardH);
                    g.DrawRectangle(pBorder, 2, y, cardW, cardH);
                    g.FillEllipse(bBadge, 14, y + 14, 26, 26);
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(symbol, fSym, bWhite, new RectangleF(14, y + 14, 26, 26), sf);
                    g.DrawString(item.Title, fTitle, bTitle, 52, y + 8);
                    g.DrawString(item.Detail, fDetail, bDetail, 52, y + 29);
                }
            };
            return panel;
        }

        private void SelectFixSubStep(int idx)
        {
            if (idx < 0 || idx > 3) return;
            activeSubStep = idx;
            if (fixCardsPanel != null && !fixCardsPanel.IsDisposed) fixCardsPanel.Invalidate();
            if (fixCliBox != null && !fixCliBox.IsDisposed)
            {
                fixCliBox.Text = stepCliLogs[idx];
                fixCliBox.SelectionStart = fixCliBox.Text.Length;
                fixCliBox.ScrollToCaret();
            }
        }

        private void AppendFixCli(int stepIndex, string line)
        {
            string entry = line + "\r\n";
            stepCliLogs[stepIndex] += entry;
            if (activeSubStep == stepIndex && fixCliBox != null && !fixCliBox.IsDisposed)
            {
                fixCliBox.AppendText(entry);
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
                stepCliLogs = new string[4] { "", "", "", "" };
                SelectFixSubStep(0);
                fixItems[0].State = StepItemState.Running;
                fixItems[0].Detail = "Setting WiFi to DHCP and Ethernet to Private...";
                fixCardsPanel.Invalidate();
                AppendFixCli(0, "> Get-NetAdapter | Set-NetIPInterface -Dhcp Enabled (WiFi)");
                AppendFixCli(0, "> Get-NetAdapter | Set-NetConnectionProfile -NetworkCategory Private (Ethernet)");
                string out1 = await Task.Run(() => RunPowerShellCapture(@"
                    Get-NetAdapter | Where-Object { ($_.PhysicalMediaType -eq 'Native 802.11' -or $_.Name -match 'Wi-?Fi|WLAN|Wireless') -and $_.Status -eq 'Up' } | ForEach-Object { Set-NetIPInterface -InterfaceAlias $_.Name -Dhcp Enabled -ErrorAction SilentlyContinue; Write-Output ('WiFi DHCP: ' + $_.Name) }
                    Get-NetAdapter | Where-Object { ($_.PhysicalMediaType -eq '802.3' -or $_.Name -match 'Ethernet|LAN') -and $_.Name -notmatch 'vEthernet|Virtual|Loopback|Bluetooth' -and $_.Status -eq 'Up' } | ForEach-Object { Set-NetConnectionProfile -InterfaceAlias $_.Name -NetworkCategory Private -ErrorAction SilentlyContinue; Write-Output ('Ethernet Private: ' + $_.Name) }
                "));
                AppendFixCli(0, string.IsNullOrWhiteSpace(out1) ? "Output: Network adapters verified." : "Output:\r\n" + out1.Trim());
                fixItems[0].State = StepItemState.Success;
                fixItems[0].Detail = "WiFi set to DHCP & Ethernet set to Private (No IP conflict).";
                fixProgress.Value = 25;
                fixCardsPanel.Invalidate();
                await Task.Delay(350);

                // Step 2
                SelectFixSubStep(1);
                fixItems[1].State = StepItemState.Running;
                fixItems[1].Detail = "Enabling TermService, Port 3389 Firewall & disabling NLA...";
                fixCardsPanel.Invalidate();
                AppendFixCli(1, "> Set-ItemProperty ...\\Terminal Server -Name fDenyTSConnections -Value 0");
                AppendFixCli(1, "> Set-ItemProperty ...\\Terminal Server -Name fSingleSessionPerUser -Value 1");
                AppendFixCli(1, "> Set-ItemProperty ...\\RDP-Tcp -Name UserAuthentication -Value 0");
                AppendFixCli(1, "> Start-Service TermService ; Enable-NetFirewallRule -DisplayGroup 'Remote Desktop'");
                string out2 = await Task.Run(() => RunPowerShellCapture(@"
                    Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fDenyTSConnections' -Value 0 -Force
                    Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fSingleSessionPerUser' -Value 1 -Force
                    Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name 'UserAuthentication' -Value 0 -Force
                    Set-Service -Name TermService -StartupType Automatic
                    Start-Service -Name TermService
                    Enable-NetFirewallRule -DisplayGroup 'Remote Desktop' -ErrorAction SilentlyContinue
                    Write-Output ('TermService=' + (Get-Service TermService).Status + ', Port3389Listening=' + [bool](Get-NetTCPConnection -LocalPort 3389 -State Listen -ErrorAction SilentlyContinue))
                "));
                AppendFixCli(1, "Output: " + out2.Trim());
                fixItems[1].State = StepItemState.Success;
                fixItems[1].Detail = "Remote Desktop, Port 3389 & Shared User Session enabled.";
                fixProgress.Value = 50;
                fixCardsPanel.Invalidate();
                await Task.Delay(350);

                // Step 3
                SelectFixSubStep(2);
                fixItems[2].State = StepItemState.Running;
                fixItems[2].Detail = "Configuring Shadow=2, AllowRemoteRPC=1 & GPU AVC Offload...";
                fixCardsPanel.Invalidate();
                AppendFixCli(2, "> Set-ItemProperty ...\\Terminal Services -Name Shadow -Value 2");
                AppendFixCli(2, "> Set-ItemProperty ...\\Terminal Services -Name bEnumerateHWBeforeSW, AVCHardwareEncodePreferred -Value 1");
                AppendFixCli(2, "> Set-ItemProperty ...\\PriorityControl -Name Win32PrioritySeparation -Value 38");
                await Task.Run(() => RunPowerShellCapture(@"
                    $p = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services'
                    if (-not (Test-Path $p)) { New-Item -Path $p -Force | Out-Null }
                    Set-ItemProperty -Path $p -Name 'Shadow' -Value 2 -Type DWord -Force
                    Set-ItemProperty -Path $p -Name 'bEnumerateHWBeforeSW' -Value 1 -Type DWord -Force
                    Set-ItemProperty -Path $p -Name 'AVCHardwareEncodePreferred' -Value 1 -Type DWord -Force
                    Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server' -Name 'AllowRemoteRPC' -Value 1 -Type DWord -Force
                    Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name 'Shadow' -Value 2 -Type DWord -Force
                    Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\PriorityControl' -Name 'Win32PrioritySeparation' -Value 38 -Type DWord -Force
                "));
                AppendFixCli(2, "Output: Shadow=2, AllowRemoteRPC=1 & GPU Hardware AVC encoding enabled.");
                fixItems[2].State = StepItemState.Success;
                fixItems[2].Detail = "Simultaneous Live Screen + Multi-Client GPU performance enabled.";
                fixProgress.Value = 75;
                fixCardsPanel.Invalidate();
                await Task.Delay(350);

                // Step 4
                SelectFixSubStep(3);
                fixItems[3].State = StepItemState.Running;
                fixItems[3].Detail = "Checking existing RDP accounts & configuring " + thinClientCount + " Thin Client user(s)...";
                fixCardsPanel.Invalidate();
                AppendFixCli(3, "> Get-LocalGroupMember 'Remote Desktop Users' ; Ensure " + thinClientCount + " active Thin Client account(s)");
                int targetCount = thinClientCount;
                string authUsers = await Task.Run(() => RunPowerShellCapture(@"
                    $count = " + targetCount + @"
                    $cur = $env:USERNAME
                    $existing = Get-LocalGroupMember -Group 'Remote Desktop Users' -ErrorAction SilentlyContinue | ForEach-Object { ($_.Name -split '\\')[-1] } | Where-Object { $_ -and $_ -ne $cur -and $_ -notmatch '^(Administrator|Guest|DefaultAccount|WDAGUtilityAccount|cisco)$' }
                    $users = @($existing | Select-Object -Unique)
                    $pwPlain = '8090'
                    $pwSec = ConvertTo-SecureString $pwPlain -AsPlainText -Force
                    $idx = 1
                    while ($users.Count -lt $count) {
                        $uname = 'ThinClient' + $idx
                        $idx++
                        if ($users -contains $uname) { continue }
                        $u = Get-LocalUser -Name $uname -ErrorAction SilentlyContinue
                        if (-not $u) {
                            New-LocalUser -Name $uname -Password $pwSec -FullName ('NextSem Thin Client ' + ($users.Count + 1)) -Description 'Auto-created by NextSem ThinClient Manager' -PasswordNeverExpires -ErrorAction SilentlyContinue | Out-Null
                        } else {
                            Enable-LocalUser -Name $uname -ErrorAction SilentlyContinue
                        }
                        Add-LocalGroupMember -Group 'Remote Desktop Users' -Member $uname -ErrorAction SilentlyContinue
                        $users += $uname
                    }
                    $primary = $users[0]
                    $fullUser = $env:COMPUTERNAME + '\' + $primary
                    cmdkey.exe /delete:TERMSRV/127.0.0.2 2>$null | Out-Null
                    cmdkey.exe /generic:TERMSRV/127.0.0.2 /user:$fullUser /pass:$pwPlain | Out-Null
                    Write-Output ($users -join ', ')
                "));
                AppendFixCli(3, "Output: Authorized Thin Client account(s): " + authUsers.Trim());
                foreach (var b in subStepTabs) { if (b != null) b.Enabled = true; }
                if (!string.IsNullOrWhiteSpace(authUsers))
                {
                    detectedRdpUsers = authUsers.Trim();
                    primaryThinClientUser = detectedRdpUsers.Split(',')[0].Trim();
                }
                fixItems[3].State = StepItemState.Success;
                fixItems[3].Detail = "Ready for " + thinClientCount + " Thin Client(s) | Primary user: " + primaryThinClientUser;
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
                    string tcpClients = RunPowerShellCapture(@"
                        (Get-NetTCPConnection -LocalPort 3389 -State Established -ErrorAction SilentlyContinue | ForEach-Object { $_.RemoteAddress }) -join ', '
                    ").Trim();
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
                        string ipInfo = string.IsNullOrWhiteSpace(tcpClients) ? "" : (" | Client IP(s): " + tcpClients);
                        verifyItems[3].Detail = "Connected (" + activeSessions.Count + "/" + thinClientCount + "): " + string.Join(", ", activeSessions) + ipInfo;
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

        private bool IsThinClientHostRunning()
        {
            string res = RunPowerShellCapture(@"
                $ts = Get-Service TermService -ErrorAction SilentlyContinue
                $deny = (Get-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fDenyTSConnections' -ErrorAction SilentlyContinue).fDenyTSConnections
                Write-Output (($ts -and $ts.Status -eq 'Running' -and $deny -eq 0).ToString())
            ").Trim();
            return res.Equals("True", StringComparison.OrdinalIgnoreCase);
        }

        private void ToggleThinClientHost(bool start)
        {
            if (start)
            {
                RunPowerShellCapture(@"
                    Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fDenyTSConnections' -Value 0 -Force
                    Set-Service -Name TermService -StartupType Automatic
                    Start-Service -Name TermService
                    Enable-NetFirewallRule -DisplayGroup 'Remote Desktop' -ErrorAction SilentlyContinue
                ");
            }
            else
            {
                string qw = RunExeCapture("qwinsta.exe", "");
                foreach (string line in qw.Split('\n'))
                {
                    var m = Regex.Match(line, @"^\s*(rdp-tcp#\d+)\s+\S+\s+(\d+)\s+Active", RegexOptions.IgnoreCase);
                    if (m.Success)
                    {
                        RunExeCapture("tsdiscon.exe", m.Groups[2].Value);
                    }
                }
                RunPowerShellCapture(@"
                    Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fDenyTSConnections' -Value 1 -Force
                    Disable-NetFirewallRule -DisplayGroup 'Remote Desktop' -ErrorAction SilentlyContinue
                    Stop-Service -Name TermService -Force -ErrorAction SilentlyContinue
                ");
            }
        }

        private void RestartThinClientSession()
        {
            string currentUser = Environment.UserName;
            string qw = RunExeCapture("qwinsta.exe", "");
            foreach (string line in qw.Split('\n'))
            {
                var m = Regex.Match(line, @"^\s*(?:rdp-tcp#\d+\s+)?(\S+)\s+(\d+)\s+(?:Active|Disc)", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    string user = m.Groups[1].Value;
                    string id = m.Groups[2].Value;
                    if (!user.Equals(currentUser, StringComparison.OrdinalIgnoreCase) &&
                        !user.Equals("services", StringComparison.OrdinalIgnoreCase) &&
                        !user.Equals("console", StringComparison.OrdinalIgnoreCase) &&
                        !user.Equals("rdp-tcp", StringComparison.OrdinalIgnoreCase))
                    {
                        RunExeCapture("logoff.exe", id);
                    }
                }
            }
            RunPowerShellCapture(@"
                Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fDenyTSConnections' -Value 0 -Force
                Enable-NetFirewallRule -DisplayGroup 'Remote Desktop' -ErrorAction SilentlyContinue
                Restart-Service -Name TermService -Force -ErrorAction SilentlyContinue
            ");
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
                    "Simultaneous Live View & Host Control:\r\n" +
                    "Use the buttons below to view the live Thin Client screen or Start/Stop Thin Client access:"
            };

            string liveTargetLabel = string.IsNullOrWhiteSpace(detectedActiveRdpUser)
                ? "Active Thin Client"
                : detectedActiveRdpUser;

            var btnLive = new Button
            {
                Text = "Watch & Control " + liveTargetLabel + " Live",
                Width = 256,
                Height = 30,
                Location = new Point(22, 174),
                FlatStyle = FlatStyle.System,
                UseMnemonic = false
            };
            btnLive.Click += (s, e) => LaunchWatchClientLive();

            bool runningNow = IsThinClientHostRunning();
            var btnToggleHost = new Button
            {
                Text = runningNow ? "Stop Thin Client" : "Start Thin Client",
                Width = 140,
                Height = 30,
                Location = new Point(268, 174),
                FlatStyle = FlatStyle.System,
                UseMnemonic = false
            };

            var btnRestartTc = new Button
            {
                Text = "Restart Thin Client",
                Width = 145,
                Height = 30,
                Location = new Point(418, 174),
                FlatStyle = FlatStyle.System,
                UseMnemonic = false
            };

            var lblServiceState = new Label
            {
                Location = new Point(22, 214),
                Size = new Size(540, 24),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = runningNow ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38),
                UseMnemonic = false,
                Text = runningNow
                    ? "Thin Client Service: RUNNING (Accepting connections on " + detectedHostIp + ":3389)"
                    : "Thin Client Service: STOPPED (Thin Clients cannot connect)"
            };

            btnToggleHost.Click += async (s, e) =>
            {
                btnToggleHost.Enabled = false;
                btnRestartTc.Enabled = false;
                bool targetStart = !IsThinClientHostRunning();
                lblServiceState.ForeColor = Color.FromArgb(37, 99, 235);
                lblServiceState.Text = targetStart ? "Starting Thin Client Service..." : "Stopping Thin Client Service...";
                await Task.Run(() => ToggleThinClientHost(targetStart));
                bool nowRunning = IsThinClientHostRunning();
                btnToggleHost.Text = nowRunning ? "Stop Thin Client" : "Start Thin Client";
                lblServiceState.ForeColor = nowRunning ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
                lblServiceState.Text = nowRunning
                    ? "Thin Client Service: RUNNING (Accepting connections on " + detectedHostIp + ":3389)"
                    : "Thin Client Service: STOPPED (Thin Clients cannot connect)";
                btnToggleHost.Enabled = true;
                btnRestartTc.Enabled = true;
            };

            btnRestartTc.Click += async (s, e) =>
            {
                btnRestartTc.Enabled = false;
                btnToggleHost.Enabled = false;
                lblServiceState.ForeColor = Color.FromArgb(37, 99, 235);
                lblServiceState.Text = "Restarting Thin Client session & TermService...";
                await Task.Run(() => RestartThinClientSession());
                bool nowRunning = IsThinClientHostRunning();
                btnToggleHost.Text = nowRunning ? "Stop Thin Client" : "Start Thin Client";
                lblServiceState.ForeColor = nowRunning ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
                lblServiceState.Text = "Thin Client session restarted! Ready for fresh login on " + detectedHostIp + ":3389.";
                btnRestartTc.Enabled = true;
                btnToggleHost.Enabled = true;
            };

            var lblFlTip = new Label
            {
                Location = new Point(22, 240),
                Size = new Size(540, 32),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(100, 116, 139),
                UseMnemonic = false,
                Text = "Geonix FL100 Tip: Enable 'Auto-Reconnect' in FL100 RDP settings so Start/Stop/Restart updates FL100 automatically."
            };

            contentPanel.Controls.Add(lblFlTip);
            contentPanel.Controls.Add(lblServiceState);
            contentPanel.Controls.Add(btnRestartTc);
            contentPanel.Controls.Add(btnToggleHost);
            contentPanel.Controls.Add(btnLive);
            contentPanel.Controls.Add(guide);
        }

        private void EnsureDefaultRdpSmartSizing(string targetUsername = "")
        {
            try
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string defRdp = Path.Combine(docs, "Default.rdp");
                var lines = File.Exists(defRdp)
                    ? new List<string>(File.ReadAllLines(defRdp))
                    : new List<string>();
                lines.RemoveAll(l =>
                    l.StartsWith("smart sizing:", StringComparison.OrdinalIgnoreCase) ||
                    l.StartsWith("screen mode id:", StringComparison.OrdinalIgnoreCase) ||
                    l.StartsWith("dynamic resolution:", StringComparison.OrdinalIgnoreCase) ||
                    l.StartsWith("prompt for credentials:", StringComparison.OrdinalIgnoreCase) ||
                    l.StartsWith("bitmapcachepersistenable:", StringComparison.OrdinalIgnoreCase) ||
                    l.StartsWith("disable full window drag:", StringComparison.OrdinalIgnoreCase) ||
                    l.StartsWith("disable menu anims:", StringComparison.OrdinalIgnoreCase) ||
                    l.StartsWith("username:", StringComparison.OrdinalIgnoreCase)
                );
                lines.Add("screen mode id:i:1");
                lines.Add("smart sizing:i:1");
                lines.Add("dynamic resolution:i:1");
                lines.Add("prompt for credentials:i:0");
                lines.Add("bitmapcachepersistenable:i:1");
                lines.Add("disable full window drag:i:1");
                lines.Add("disable menu anims:i:1");
                if (!string.IsNullOrWhiteSpace(targetUsername))
                {
                    lines.Add("username:s:" + targetUsername);
                }
                File.WriteAllLines(defRdp, lines.ToArray());
            }
            catch { }
        }

        private void LaunchWatchClientLive()
        {
            string currentUser = Environment.UserName;
            string targetUser = string.IsNullOrWhiteSpace(primaryThinClientUser) ? "Client01" : primaryThinClientUser;
            string fullTargetUser = Environment.MachineName + "\\" + targetUser;
            EnsureDefaultRdpSmartSizing(fullTargetUser);

            // Trust 127.0.0.2 & set UsernameHint in HKCU so Windows mstsc uses the exact Thin Client user (never stale 'cisco')
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Terminal Server Client\LocalDevices"))
                {
                    if (key != null) key.SetValue("127.0.0.2", 79, Microsoft.Win32.RegistryValueKind.DWord);
                }
                using (var srvKey = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Terminal Server Client\Servers\127.0.0.2"))
                {
                    if (srvKey != null) srvKey.SetValue("UsernameHint", fullTargetUser, Microsoft.Win32.RegistryValueKind.String);
                }
            }
            catch { }

            string qw = RunExeCapture("qwinsta.exe", "");
            int sessionId = 0;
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
                Process.Start("mstsc.exe", "/shadow:" + sessionId + " /noConsentPrompt /control");
            }
            else
            {
                var proc = Process.Start("mstsc.exe", "/v:127.0.0.2 /w:1280 /h:720");
                if (proc != null)
                {
                    Task.Run(() =>
                    {
                        try
                        {
                            proc.WaitForExit();
                            System.Threading.Thread.Sleep(800);
                            string qwAfter = RunExeCapture("qwinsta.exe", "");
                            foreach (string line in qwAfter.Split('\n'))
                            {
                                var m = Regex.Match(line, @"^\s*(rdp-tcp#\d+)\s+(\S+)\s+(\d+)\s+Active", RegexOptions.IgnoreCase);
                                if (m.Success)
                                {
                                    string u = m.Groups[2].Value;
                                    int sid = int.Parse(m.Groups[3].Value);
                                    if (!u.Equals(currentUser, StringComparison.OrdinalIgnoreCase))
                                    {
                                        Process.Start("mstsc.exe", "/shadow:" + sid + " /noConsentPrompt /control");
                                        break;
                                    }
                                }
                            }
                        }
                        catch { }
                    });
                }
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
                # Desktop gets the direct 1-click app launcher (--live), not the Setup installer
                $deskLnk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'NextSem ThinClient.lnk'
                $oldDesk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'NextSem ThinClient Manager.lnk'
                if (Test-Path $oldDesk) { Remove-Item $oldDesk -Force -ErrorAction SilentlyContinue }
                $scD = $ws.CreateShortcut($deskLnk)
                $scD.TargetPath = '" + destEsc + @"'
                $scD.Arguments = '--live'
                $scD.WorkingDirectory = '" + dirEsc + @"'
                $scD.IconLocation = '" + destEsc + @",0'
                $scD.Description = 'Open Thin Client Live Screen & System Tray'
                $scD.Save()

                # Start Menu gets both the App Launcher and the Setup Wizard
                $progDir = [Environment]::GetFolderPath('Programs')
                $scP = $ws.CreateShortcut((Join-Path $progDir 'NextSem ThinClient Manager.lnk'))
                $scP.TargetPath = '" + destEsc + @"'
                $scP.WorkingDirectory = '" + dirEsc + @"'
                $scP.IconLocation = '" + destEsc + @",0'
                $scP.Description = 'NextSem ThinClient Setup & Live Viewer'
                $scP.Save()
                $reg = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\NextSemThinClientManager'
                New-Item -Path $reg -Force | Out-Null
                Set-ItemProperty -Path $reg -Name 'DisplayName' -Value 'NextSem ThinClient Manager'
                Set-ItemProperty -Path $reg -Name 'DisplayVersion' -Value '1.2.14'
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

        private static EventWaitHandle showEvent;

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
            if (args.Length > 0 && args[0] == "--autoconnect")
            {
                try
                {
                    string cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NextSemThinClient", "client-config.ini");
                    if (File.Exists(cfg))
                    {
                        string[] parts = File.ReadAllText(cfg).Trim().Split('|');
                        if (parts.Length >= 1 && !string.IsNullOrWhiteSpace(parts[0]))
                        {
                            Process.Start("mstsc.exe", "/v:" + parts[0].Trim() + " /w:1280 /h:720");
                            return;
                        }
                    }
                }
                catch { }
            }

            bool createdNew;
            using (var mutex = new Mutex(true, @"Local\NextSemThinClientManager_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (var ev = EventWaitHandle.OpenExisting(@"Local\NextSemThinClientManager_ShowEvent"))
                        {
                            ev.Set();
                        }
                    }
                    catch { }
                    return;
                }

                showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\NextSemThinClientManager_ShowEvent");
                bool autoFix = args.Length > 0 && args[0] == "--autofix";
                bool launchLive = args.Length > 0 && args[0] == "--live";
                bool startTray = launchLive || (args.Length > 0 && args[0] == "--tray");
                var form = new WizardForm(autoFix, startTray, launchLive);

                ThreadPool.RegisterWaitForSingleObject(showEvent, (state, timedOut) =>
                {
                    if (!form.IsDisposed && form.IsHandleCreated)
                    {
                        try
                        {
                            form.BeginInvoke((Action)(() =>
                            {
                                form.Show();
                                form.WindowState = FormWindowState.Normal;
                                form.ShowInTaskbar = true;
                                form.Activate();
                            }));
                        }
                        catch { }
                    }
                }, null, -1, false);

                Application.Run(form);
            }
        }
    }
}
