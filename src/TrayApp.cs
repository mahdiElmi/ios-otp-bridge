using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace OtpBridge
{
    public class TrayApp : Application
    {
        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_ID = 0x4F54; // 'OT'
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_NOREPEAT = 0x4000;
        private const uint VK_V = 0x56;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        private AppConfig _config;
        private HttpBridgeServer _server;
        private PillWindow _pill;
        private Forms.NotifyIcon _trayIcon;
        private HwndSource _hotkeySource;
        private Mutex _singleInstanceMutex;

        private readonly object _otpLock = new object();
        private OtpResult _latestOtp;
        private OtpResult _pasting;

        [STAThread]
        public static void Main()
        {
            TrayApp app = new TrayApp();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.Run();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "Local\\IosOtpBridge_SingleInstance_v1", out createdNew);
            if (!createdNew)
            {
                Shutdown();
                return;
            }

            _config = ConfigManager.LoadOrCreate();

            _pill = new PillWindow(
                _config,
                OnPasteRequestedFromClick,
                OnCopyRequested,
                OnPillDismissed);

            RegisterGlobalHotkey();
            SetupTrayIcon();

            _server = new HttpBridgeServer(_config, OnOtpReceivedFromServer, GetActiveOtp);
            try
            {
                _server.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Could not start OTP listener on port " + _config.Port + ":\n" + ex.Message,
                    "iOS OTP Bridge",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown();
                return;
            }

            List<string> ips = HttpBridgeServer.GetPreferredLocalIps();
            string primaryIp = ips.Count > 0 ? ips[0] : "127.0.0.1";
            _trayIcon.ShowBalloonTip(
                3000,
                "iOS OTP Bridge running",
                "Listening on " + primaryIp + ":" + _config.Port + "  |  Paste hotkey: Ctrl+Alt+V",
                Forms.ToolTipIcon.Info);
        }

        private void RegisterGlobalHotkey()
        {
            HwndSourceParameters p = new HwndSourceParameters("IosOtpBridgeHotkeyHost");
            p.Width = 0;
            p.Height = 0;
            p.WindowStyle = 0;
            _hotkeySource = new HwndSource(p);
            _hotkeySource.AddHook(HotkeyWndProc);
            RegisterHotKey(_hotkeySource.Handle, HOTKEY_ID, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_V);
        }

        private IntPtr HotkeyWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                OtpResult otp = GetActiveOtp();
                if (otp != null)
                {
                    PerformPasteAsync(otp, true);
                }
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void SetupTrayIcon()
        {
            _trayIcon = new Forms.NotifyIcon();
            _trayIcon.Icon = CreateTrayIcon();
            _trayIcon.Text = "iOS OTP Bridge (Ctrl+Alt+V)";
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate
            {
                TriggerTestOtp();
            };

            RebuildContextMenu();
        }

        private void RebuildContextMenu()
        {
            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            List<string> ips = HttpBridgeServer.GetPreferredLocalIps();
            string primaryIp = ips.Count > 0 ? ips[0] : "127.0.0.1";
            string endpoint = "http://" + primaryIp + ":" + _config.Port + "/otp";

            Forms.ToolStripMenuItem header = new Forms.ToolStripMenuItem("Endpoint: " + endpoint);
            header.Enabled = false;
            menu.Items.Add(header);

            Forms.ToolStripMenuItem copyEndpoint = new Forms.ToolStripMenuItem("Copy Endpoint URL (IP)");
            copyEndpoint.Click += delegate
            {
                List<string> liveIps = HttpBridgeServer.GetPreferredLocalIps();
                string ip = liveIps.Count > 0 ? liveIps[0] : "127.0.0.1";
                Clipboard.SetText("http://" + ip + ":" + _config.Port + "/otp");
                _trayIcon.ShowBalloonTip(1800, "Copied IP URL", "http://" + ip + ":" + _config.Port + "/otp", Forms.ToolTipIcon.Info);
            };
            menu.Items.Add(copyEndpoint);

            string bonjourUrl = "http://" + Environment.MachineName + ".local:" + _config.Port + "/otp";
            Forms.ToolStripMenuItem copyBonjour = new Forms.ToolStripMenuItem("Copy Bonjour URL (" + Environment.MachineName + ".local)");
            copyBonjour.Click += delegate
            {
                Clipboard.SetText(bonjourUrl);
                _trayIcon.ShowBalloonTip(1800, "Copied Bonjour URL", bonjourUrl, Forms.ToolTipIcon.Info);
            };
            menu.Items.Add(copyBonjour);

            Forms.ToolStripMenuItem copyToken = new Forms.ToolStripMenuItem("Copy Secret Token");
            copyToken.Click += delegate
            {
                Clipboard.SetText(_config.Token);
                _trayIcon.ShowBalloonTip(1800, "Copied Token", "Paste into X-OTP-Token header in iOS Shortcuts.", Forms.ToolTipIcon.Info);
            };
            menu.Items.Add(copyToken);

            menu.Items.Add(new Forms.ToolStripSeparator());

            Forms.ToolStripMenuItem testItem = new Forms.ToolStripMenuItem("Test Floating Pill (482 910)");
            testItem.Click += delegate { TriggerTestOtp(); };
            menu.Items.Add(testItem);

            Forms.ToolStripMenuItem pasteLastItem = new Forms.ToolStripMenuItem("Paste Active Code (Ctrl+Alt+V)");
            pasteLastItem.Click += delegate
            {
                OtpResult otp = GetActiveOtp();
                if (otp != null) PerformPasteAsync(otp, false);
            };
            menu.Items.Add(pasteLastItem);

            menu.Items.Add(new Forms.ToolStripSeparator());

            Forms.ToolStripMenuItem modeType = new Forms.ToolStripMenuItem("Paste Mode: Type Digits (Keep Clipboard)");
            modeType.Checked = (_config.PasteMode == "type");
            modeType.Click += delegate
            {
                _config.PasteMode = "type";
                ConfigManager.Save(_config);
                RebuildContextMenu();
            };
            menu.Items.Add(modeType);

            Forms.ToolStripMenuItem modeClip = new Forms.ToolStripMenuItem("Paste Mode: Ctrl+V (Restore Clipboard)");
            modeClip.Checked = (_config.PasteMode == "clipboard");
            modeClip.Click += delegate
            {
                _config.PasteMode = "clipboard";
                ConfigManager.Save(_config);
                RebuildContextMenu();
            };
            menu.Items.Add(modeClip);

            Forms.ToolStripMenuItem autoCopyItem = new Forms.ToolStripMenuItem("Also Auto-Copy on Arrival");
            autoCopyItem.Checked = _config.AutoCopyToClipboard;
            autoCopyItem.Click += delegate
            {
                _config.AutoCopyToClipboard = !_config.AutoCopyToClipboard;
                ConfigManager.Save(_config);
                RebuildContextMenu();
            };
            menu.Items.Add(autoCopyItem);

            Forms.ToolStripMenuItem resetPosItem = new Forms.ToolStripMenuItem("Reset Pill Position");
            resetPosItem.Click += delegate { _pill.ResetPosition(); };
            menu.Items.Add(resetPosItem);

            menu.Items.Add(new Forms.ToolStripSeparator());

            Forms.ToolStripMenuItem firewallItem = new Forms.ToolStripMenuItem("Allow Windows Firewall (Admin)");
            firewallItem.Click += delegate { RunFirewallHelper(); };
            menu.Items.Add(firewallItem);

            Forms.ToolStripMenuItem startupItem = new Forms.ToolStripMenuItem("Start with Windows");
            startupItem.Checked = ConfigManager.IsStartupEnabled();
            startupItem.Click += delegate
            {
                bool next = !ConfigManager.IsStartupEnabled();
                ConfigManager.SetStartupEnabled(next);
                RebuildContextMenu();
            };
            menu.Items.Add(startupItem);

            Forms.ToolStripMenuItem openFolderItem = new Forms.ToolStripMenuItem("Open App Folder");
            openFolderItem.Click += delegate
            {
                try { Process.Start("explorer.exe", ConfigManager.BaseDir); } catch { }
            };
            menu.Items.Add(openFolderItem);

            menu.Items.Add(new Forms.ToolStripSeparator());

            Forms.ToolStripMenuItem quitItem = new Forms.ToolStripMenuItem("Quit");
            quitItem.Click += delegate { Shutdown(); };
            menu.Items.Add(quitItem);

            menu.Opening += delegate
            {
                List<string> liveIps = HttpBridgeServer.GetPreferredLocalIps();
                string ip = liveIps.Count > 0 ? liveIps[0] : "127.0.0.1";
                header.Text = "Endpoint: http://" + ip + ":" + _config.Port + "/otp";
                pasteLastItem.Enabled = (GetActiveOtp() != null);
            };

            _trayIcon.ContextMenuStrip = menu;
        }

        private void OnOtpReceivedFromServer(OtpResult otp)
        {
            lock (_otpLock)
            {
                _latestOtp = otp;
            }

            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (otp != GetActiveOtp()) return;
                if (_config.AutoCopyToClipboard)
                {
                    try { Clipboard.SetText(otp.Code); } catch { }
                }
                if (_pasting != otp) _pasting = null;
                _pill.ShowOtp(otp);
            }));
        }

        private OtpResult GetActiveOtp()
        {
            lock (_otpLock)
            {
                if (_latestOtp == null) return null;
                double age = (DateTime.UtcNow - _latestOtp.ReceivedAtUtc).TotalSeconds;
                if (age >= _config.TtlSeconds)
                {
                    _latestOtp = null;
                    return null;
                }
                return _latestOtp;
            }
        }

        private void OnPasteRequestedFromClick(OtpResult otp)
        {
            PerformPasteAsync(otp, false);
        }

        private bool OnCopyRequested(OtpResult otp)
        {
            try
            {
                Clipboard.SetText(otp.Code);
                return true;
            }
            catch (ExternalException)
            {
                return false;
            }
        }

        private void OnPillDismissed(OtpResult otp)
        {
            lock (_otpLock)
            {
                if (_latestOtp == otp) _latestOtp = null;
            }
            if (_pasting == otp) _pasting = null;
        }

        private void PerformPasteAsync(OtpResult otp, bool waitModifiers)
        {
            if (otp == null || otp == _pasting || otp != GetActiveOtp()) return;
            _pasting = otp;
            string code = otp.Code;
            string mode = _config.PasteMode;
            int delayMs = _config.TypeDelayMs;

            ThreadPool.QueueUserWorkItem(delegate
            {
                bool sent = true;
                if (mode == "clipboard")
                {
                    InputInjector.PasteViaClipboardPreserving(code, Dispatcher, waitModifiers);
                }
                else
                {
                    sent = InputInjector.TypeUnicodeText(code, delayMs, waitModifiers);
                }

                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (sent) _pill.ShowPastedConfirmationAndHide(otp);
                    else if (_pasting == otp) _pasting = null;
                }));
            });
        }

        private void TriggerTestOtp()
        {
            OtpResult sample = OtpParser.Extract("Your login verification code is 482910.", "Messages");
            if (sample != null)
            {
                OnOtpReceivedFromServer(sample);
            }
        }

        private void RunFirewallHelper()
        {
            string scriptPath = Path.Combine(ConfigManager.BaseDir, "allow-firewall.ps1");
            if (!File.Exists(scriptPath))
            {
                MessageBox.Show("Missing allow-firewall.ps1 in " + ConfigManager.BaseDir, "iOS OTP Bridge");
                return;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + scriptPath + "\" -Port " + _config.Port;
                psi.Verb = "runas";
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch
            {
            }
        }

        private static Icon CreateTrayIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (GraphicsPath bg = RoundedRect(new Rectangle(2, 2, 28, 28), 8))
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new System.Drawing.Point(0, 2),
                    new System.Drawing.Point(0, 30),
                    Color.FromArgb(64, 214, 100),
                    Color.FromArgb(28, 152, 62)))
                {
                    g.FillPath(brush, bg);
                }

                using (SolidBrush white = new SolidBrush(Color.White))
                {
                    g.FillEllipse(white, 8, 9, 16, 12);
                    g.FillPolygon(white, new System.Drawing.Point[]
                    {
                        new System.Drawing.Point(10, 19),
                        new System.Drawing.Point(8, 24),
                        new System.Drawing.Point(15, 20)
                    });
                }

                IntPtr hIcon = bmp.GetHicon();
                Icon cloned = (Icon)Icon.FromHandle(hIcon).Clone();
                DestroyIcon(hIcon);
                return cloned;
            }
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                if (_hotkeySource != null)
                {
                    UnregisterHotKey(_hotkeySource.Handle, HOTKEY_ID);
                    _hotkeySource.Dispose();
                }
            }
            catch { }

            try
            {
                if (_server != null) _server.Dispose();
            }
            catch { }

            try
            {
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
            }
            catch { }

            try
            {
                if (_singleInstanceMutex != null)
                {
                    _singleInstanceMutex.ReleaseMutex();
                    _singleInstanceMutex.Dispose();
                }
            }
            catch { }

            base.OnExit(e);
        }
    }
}
