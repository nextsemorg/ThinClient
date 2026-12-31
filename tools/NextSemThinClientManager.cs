using System;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Security.Principal;
using System.Text.RegularExpressions;

namespace NextSemThinClientManager
{
    class Program
    {
        static bool IsAdministrator()
        {
            var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }

        static void ElevateAndRestart(string extraArgs = "")
        {
            try
            {
                var exePath = Process.GetCurrentProcess().MainModule.FileName;
                var psi = new ProcessStartInfo(exePath, extraArgs)
                {
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                Environment.Exit(0);
            }
            catch
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[ERROR] Administrator permission is required for this step.");
                Console.ResetColor();
            }
        }

        static int RunPowerShell(string script, bool wait = true)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + script.Replace("\"", "\\\"") + "\"",
                UseShellExecute = false,
                RedirectStandardOutput = wait,
                RedirectStandardError = wait,
                CreateNoWindow = false
            };
            var proc = Process.Start(psi);
            if (wait && proc != null)
            {
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                if (!string.IsNullOrWhiteSpace(stdout)) Console.WriteLine(stdout);
                if (!string.IsNullOrWhiteSpace(stderr))
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine(stderr);
                    Console.ResetColor();
                }
                return proc.ExitCode;
            }
            return 0;
        }

        static string RunCapture(string fileName, string args)
        {
            try
            {
                var psi = new ProcessStartInfo(fileName, args)
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                var p = Process.Start(psi);
                string output = p.StandardOutput.ReadToEnd() + "\n" + p.StandardError.ReadToEnd();
                p.WaitForExit();
                return output;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        static void PrintHeader()
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("=====================================================================");
            Console.WriteLine("       NextSem ThinClient Manager & Guided Setup Wizard (v1.1)       ");
            Console.WriteLine("=====================================================================");
            Console.ResetColor();
            Console.WriteLine("  Admin Mode: " + (IsAdministrator() ? "YES (Ready for System Fixes)" : "NO (Will auto-elevate when needed)"));
            Console.WriteLine("  Host IP   : 192.168.10.1 (Ethernet)  |  Thin Client: 192.168.10.10");
            Console.WriteLine("---------------------------------------------------------------------");
        }

        static void AutoFixAll()
        {
            if (!IsAdministrator())
            {
                Console.WriteLine("Requesting Administrator privileges...");
                ElevateAndRestart("--autofix");
                return;
            }

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n[1/5] Fixing WiFi DHCP & Ethernet Private Profile...");
            Console.ResetColor();
            RunPowerShell(@"
                Get-NetAdapter | Where-Object { $_.Name -match 'Wi-?Fi' -and $_.Status -eq 'Up' } | ForEach-Object {
                    Set-NetIPInterface -InterfaceAlias $_.Name -Dhcp Enabled -ErrorAction SilentlyContinue
                }
                Get-NetAdapter | Where-Object { $_.Name -match 'Ethernet' -and $_.Status -eq 'Up' } | ForEach-Object {
                    Set-NetConnectionProfile -InterfaceAlias $_.Name -NetworkCategory Private -ErrorAction SilentlyContinue
                }
            ");

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("[2/5] Enabling Remote Desktop, Port 3389 Firewall & Disabling NLA...");
            Console.ResetColor();
            RunPowerShell(@"
                Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fDenyTSConnections' -Value 0 -Force
                Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server' -Name 'fSingleSessionPerUser' -Value 0 -Force
                Set-ItemProperty -Path 'HKLM:\System\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name 'UserAuthentication' -Value 0 -Force
                Set-Service -Name TermService -StartupType Automatic
                Start-Service -Name TermService
                Enable-NetFirewallRule -DisplayGroup 'Remote Desktop' -ErrorAction SilentlyContinue
            ");

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("[3/5] Enabling Simultaneous Screen Shadowing (Shadow=2, AllowRemoteRPC=1)...");
            Console.ResetColor();
            RunPowerShell(@"
                $regPolicy = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services'
                if (-not (Test-Path $regPolicy)) { New-Item -Path $regPolicy -Force | Out-Null }
                Set-ItemProperty -Path $regPolicy -Name 'Shadow' -Value 2 -Type DWord -Force
                Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server' -Name 'AllowRemoteRPC' -Value 1 -Type DWord -Force
                Set-ItemProperty -Path 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name 'Shadow' -Value 2 -Type DWord -Force
            ");

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("[4/5] Authorizing Client01 & cisco in 'Remote Desktop Users'...");
            Console.ResetColor();
            RunPowerShell(@"
                foreach ($u in @('Client01', 'cisco')) {
                    if (Get-LocalUser -Name $u -ErrorAction SilentlyContinue) {
                        Add-LocalGroupMember -Group 'Remote Desktop Users' -Member $u -ErrorAction SilentlyContinue
                        Write-Host ('  -> Verified user in Remote Desktop Users: ' + $u)
                    }
                }
            ");

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n[5/5] All Host Fixes Applied! Running Verification...\n");
            Console.ResetColor();
            VerifyHost();
        }

        static void VerifyHost()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("\n--- 6-Step Windows 11 Host Verification ---");
            Console.ResetColor();
            RunPowerShell(@"
                $ips = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.InterfaceAlias -notmatch 'Loopback|vEthernet|Virtual' -and $_.IPAddress -notmatch '^127\.|^169\.254\.' }
                Write-Host '[1] Active IPv4 Interfaces:' -ForegroundColor Yellow
                $ips | ForEach-Object { Write-Host ('    - ' + $_.InterfaceAlias + ': ' + $_.IPAddress) }
                $ts = Get-Service TermService -ErrorAction SilentlyContinue
                Write-Host ('[2] TermService: ' + $ts.Status + ' (' + $ts.StartType + ')') -ForegroundColor Green
                $p3389 = Get-NetTCPConnection -LocalPort 3389 -State Listen -ErrorAction SilentlyContinue
                Write-Host ('[3] Port 3389 Listening: ' + [bool]$p3389) -ForegroundColor Green
                $rdpUsers = Get-LocalGroupMember 'Remote Desktop Users' -ErrorAction SilentlyContinue | ForEach-Object { $_.Name }
                Write-Host ('[4] Remote Desktop Users: ' + ($rdpUsers -join ', ')) -ForegroundColor Green
            ");

            Console.Write("[5] Pinging Thin Client (192.168.10.10)... ");
            try
            {
                var p = new Ping();
                var reply = p.Send("192.168.10.10", 1500);
                if (reply != null && reply.Status == IPStatus.Success)
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("ONLINE (" + reply.RoundtripTime + "ms)");
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("No reply (check LAN cable or Thin Client power)");
                }
            }
            catch
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("Unreachable");
            }
            Console.ResetColor();
        }

        static void WatchClientLive()
        {
            string qw = RunCapture("qwinsta.exe", "");
            Console.WriteLine("\nActive Sessions:\n" + qw);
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
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("[LAUNCH] Opening live simultaneous screen for Session ID " + sessionId + "...");
                Console.ResetColor();
                Process.Start("mstsc.exe", "/shadow:" + sessionId + " /noConsentPrompt /control");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("[INFO] No active Thin Client session found. Opening test RDP to 127.0.0.2...");
                Console.ResetColor();
                Process.Start("mstsc.exe", "/v:127.0.0.2");
            }
        }

        static void CreateDesktopShortcuts()
        {
            string exePath = Process.GetCurrentProcess().MainModule.FileName;
            RunPowerShell(@"
                $desktop = [Environment]::GetFolderPath('Desktop')
                $ws = New-Object -ComObject WScript.Shell
                $sc = $ws.CreateShortcut((Join-Path $desktop 'NextSem-ThinClient-Manager.lnk'))
                $sc.TargetPath = '" + exePath.Replace("'", "''") + @"'
                $sc.IconLocation = 'C:\Windows\System32\mstsc.exe,0'
                $sc.Description = 'NextSem ThinClient Guided Manager'
                $sc.Save()
                Write-Host ('Created shortcut on Desktop: ' + (Join-Path $desktop 'NextSem-ThinClient-Manager.lnk')) -ForegroundColor Green
            ");
        }

        static void ShowGuide()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("\n================ STEP-BY-STEP THIN CLIENT GUIDE ================");
            Console.ResetColor();
            Console.WriteLine("1. Windows 11 Host (THIS PC):");
            Console.WriteLine("   - Ethernet Static IP : 192.168.10.1 (Mask: 255.255.255.0, Private)");
            Console.WriteLine("   - WiFi               : Automatic DHCP (never use 192.168.10.x on WiFi)");
            Console.WriteLine("2. Thin Client Device:");
            Console.WriteLine("   - Thin Client IP     : 192.168.10.10 (Mask: 255.255.255.0, GW: 192.168.10.1)");
            Console.WriteLine("   - RDP Server / Host  : 192.168.10.1");
            Console.WriteLine("   - Username           : Client01 (or cisco)");
            Console.WriteLine("3. Simultaneous Live Screen (Host + Thin Client together):");
            Console.WriteLine("   - Never use mstsc /v:192.168.10.10 (Thin Client has no RDP server).");
            Console.WriteLine("   - Use Option [3] in this tool (mstsc /shadow:<ID> /noConsentPrompt /control).");
            Console.WriteLine("================================================================");
        }

        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--autofix")
            {
                PrintHeader();
                AutoFixAll();
                Console.WriteLine("\nPress any key to exit...");
                Console.ReadKey(true);
                return;
            }

            while (true)
            {
                PrintHeader();
                Console.WriteLine("  [1] Auto-Fix Everything (Network, RDP, Shadowing, Client01)");
                Console.WriteLine("  [2] Verify Host Readiness & Ping Thin Client (192.168.10.10)");
                Console.WriteLine("  [3] Watch & Control Client01 Live Simultaneously (Shadow View)");
                Console.WriteLine("  [4] Create Desktop Shortcut (NextSem-ThinClient-Manager.lnk)");
                Console.WriteLine("  [5] View Step-by-Step Thin Client Setup Guide");
                Console.WriteLine("  [0] Exit");
                Console.Write("\nChoose an option (0-5): ");

                var key = Console.ReadKey(true).KeyChar;
                Console.WriteLine(key);

                switch (key)
                {
                    case '1': AutoFixAll(); break;
                    case '2': VerifyHost(); break;
                    case '3': WatchClientLive(); break;
                    case '4': CreateDesktopShortcuts(); break;
                    case '5': ShowGuide(); break;
                    case '0': return;
                    default: Console.WriteLine("Invalid option."); break;
                }

                Console.WriteLine("\nPress any key to return to menu...");
                Console.ReadKey(true);
            }
        }
    }
}
