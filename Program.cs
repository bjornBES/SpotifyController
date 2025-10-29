using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TrackBar;

namespace SpotifyController
{
    internal static class Program
    {
        public static readonly string ConfigPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BjornBEs", "SpotifyController", "Config.json");
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        private const int WM_APPCOMMAND = 0x0319;
        private const int WM_HOTKEY = 0x0312;

        private enum MediaCommand
        {
            PlayPause = 0xE0000,
            Next = 0xB0000,
            Previous = 0xC0000,
            Stop = 0xD0000
        }

        private static NotifyIcon trayIcon;
        private static PopupForm popup;
        private static Config config;
        private static MessageWindow messageWindow;
        private static readonly object popupLock = new object();
        private static FileSystemWatcher configWatcher;

        [STAThread]
        private static void Main()
        {
            // Ensure Directories exists
            string dirPath = Path.GetDirectoryName(ConfigPath);
            if (!Directory.Exists(dirPath))
            {
                Directory.CreateDirectory(dirPath);
            }
            LoadConfig();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            trayIcon = new NotifyIcon
            {
                Text = "Spotify Controller",
                Icon = SystemIcons.Information,
                Visible = true,
                ContextMenuStrip = new ContextMenuStrip()
            };
            trayIcon.ContextMenuStrip.Items.Add("Reload", null, (s, e) => Reload());
            trayIcon.ContextMenuStrip.Items.Add("Exit", null, (s, e) => Application.Exit());

            messageWindow = new MessageWindow();
            RegisterHotkeys(messageWindow.Handle);

            popup = new PopupForm();
            popup.Opacity = 0;    // make invisible
            popup.Show();          // forces handle creation
            popup.Hide();          // hide immediately

            trayIcon.ShowBalloonTip(100, "Spotify Controller",
                "🎧 Ready!\nUse your configured hotkeys to control Spotify.", ToolTipIcon.Info);

            // Setup config watcher
            configWatcher = new FileSystemWatcher(AppDomain.CurrentDomain.BaseDirectory, "config.json")
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true
            };
            DateTime lastChange = DateTime.MinValue;
            configWatcher.Changed += (s, e) =>
            {
                DateTime now = DateTime.Now;
                if ((now - lastChange).TotalMilliseconds < 300) return; // debounce
                lastChange = now;
                Reload();
            };


            Application.Run();

            UnregisterHotkeys(messageWindow.Handle);
            trayIcon.Visible = false;
        }

        static void Reload()
        {
            Task.Delay(200).ContinueWith(_ =>
            {
                try
                {
                    LoadConfig();
                    trayIcon.ShowBalloonTip(500, "Spotify Controller", "🔄 Config reloaded!", ToolTipIcon.Info);
                    UnregisterHotkeys(messageWindow.Handle);
                    RegisterHotkeys(messageWindow.Handle);
                }
                catch { }
            });
        }

        // ===== CONFIG SYSTEM =====
        private static void LoadConfig()
        {
            string path = ConfigPath;
            if (!File.Exists(path))
            {
                config = Config.Default();
                File.WriteAllText(path, JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
            }
            else
            {
                string json = File.ReadAllText(path);
                config = JsonSerializer.Deserialize<Config>(json) ?? Config.Default();
            }
        }

        // ===== SPOTIFY CONTROL =====
        private static void SendToSpotify(MediaCommand command)
        {
            foreach (Process proc in Process.GetProcessesByName("Spotify"))
            {
                if (proc.MainWindowHandle != IntPtr.Zero)
                    SendMessage(proc.MainWindowHandle, WM_APPCOMMAND, proc.MainWindowHandle, (IntPtr)command);
            }
        }

        private static string GetCurrentTrack()
        {
            foreach (Process proc in Process.GetProcessesByName("Spotify"))
            {
                if (proc.MainWindowHandle != IntPtr.Zero)
                {
                    StringBuilder sb = new StringBuilder(512);
                    GetWindowText(proc.MainWindowHandle, sb, sb.Capacity);
                    string title = sb.ToString();

                    if (!string.IsNullOrEmpty(title) && !title.Equals("Spotify", StringComparison.OrdinalIgnoreCase))
                        return title;
                }
            }
            return "Spotify";
        }

        // ===== POPUP SYSTEM =====
        private static void ShowPopup(string action, string track)
        {
            if (!config.Popup.Enabled || track == "Advertising") return;

            if (popup.IsHandleCreated)
            {
                popup.Invoke(new Action(() =>
                    popup.ShowTrack(action, track, config.Popup.DurationMs, config.Popup.FadeSpeedMs)));
            }
            else
            {
                // Handle not created yet, show directly on the UI thread after Application.Run
                Task.Run(() => Application.Run(popup));
            }
        }

        // ===== HOTKEY SYSTEM =====
        private static void RegisterHotkeys(IntPtr handle)
        {
            RegisterHotKey(handle, 1, ParseModifiers(config.Hotkeys.PlayPause, out uint playKey), playKey);
            RegisterHotKey(handle, 2, ParseModifiers(config.Hotkeys.Next, out uint nextKey), nextKey);
            RegisterHotKey(handle, 3, ParseModifiers(config.Hotkeys.Previous, out uint prevKey), prevKey);
            RegisterHotKey(handle, 4, ParseModifiers(config.Hotkeys.Stop, out uint stopKey), stopKey);
        }

        private static uint ParseModifiers(string combo, out uint vk)
        {
            vk = 0;
            uint mod = 0;
            string[] parts = combo.Split(new[] { '+' }, options: StringSplitOptions.RemoveEmptyEntries);

            foreach (string p in parts)
            {
                switch (p.Trim().ToLower())
                {
                    case "ctrl": mod |= 0x0002; break;
                    case "alt": mod |= 0x0001; break;
                    case "shift": mod |= 0x0004; break;
                    default:
                        vk = (uint)(int)Enum.Parse(typeof(Keys), p, true);
                        break;
                }
            }
            return mod;
        }

        private static void UnregisterHotkeys(IntPtr handle)
        {
            for (int i = 1; i <= 4; i++)
                UnregisterHotKey(handle, i);
        }

        // ===== MESSAGE WINDOW =====
        private class MessageWindow : NativeWindow, IDisposable
        {
            public MessageWindow() => CreateHandle(new CreateParams());

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_HOTKEY)
                {
                    int id = m.WParam.ToInt32();
                    switch (id)
                    {
                        case 1:
                            SendToSpotify(MediaCommand.PlayPause);
                            break;
                        case 2:
                            SendToSpotify(MediaCommand.Next);
                            Task.Delay(600).ContinueWith(_ => ShowPopup("Next Track", GetCurrentTrack()));
                            break;
                        case 3:
                            SendToSpotify(MediaCommand.Previous);
                            Task.Delay(600).ContinueWith(_ => ShowPopup("Previous Track", GetCurrentTrack()));
                            break;
                        case 4:
                            SendToSpotify(MediaCommand.Stop);
                            break;
                    }
                }
                base.WndProc(ref m);
            }

            public void Dispose() => DestroyHandle();
        }

        // ===== SINGLE POPUP FORM =====
        private class PopupForm : Form
        {
            private readonly Label label;
            private CancellationTokenSource fadeCts;

            public PopupForm()
            {
                Size = new Size(300, 80);
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.Manual;
                ShowInTaskbar = false;
                TopMost = true;
                BackColor = Color.FromArgb(35, 35, 35);
                Opacity = 0;

                Rectangle screen = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(screen.Right - Width - 20, screen.Bottom - Height - 20);

                label = new Label
                {
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 11, FontStyle.Bold)
                };
                Controls.Add(label);
            }

            public void ShowTrack(string action, string track, int durationMs, int fadeSpeedMs)
            {
                fadeCts?.Cancel();
                fadeCts = new CancellationTokenSource();
                CancellationToken token = fadeCts.Token;

                label.Text = $"{action}\n{track}";
                if (!Visible) Show();

                Task.Run(async () =>
                {
                    try
                    {
                        // Fade in
                        for (double i = 0; i <= 1 && !token.IsCancellationRequested; i += 0.1)
                        {
                            Invoke(new Action(() => Opacity = i));
                            await Task.Delay(fadeSpeedMs, token);
                        }

                        await Task.Delay(durationMs, token);

                        // Fade out
                        for (double i = 1; i >= 0 && !token.IsCancellationRequested; i -= 0.1)
                        {
                            Invoke(new Action(() => Opacity = i));
                            await Task.Delay(fadeSpeedMs, token);
                        }

                        Invoke(new Action(() => Hide()));
                    }
                    catch (TaskCanceledException) { }
                });
            }
        }

        // ===== CONFIG STRUCTURE =====
        private class Config
        {
            public HotkeyMap Hotkeys { get; set; } = new HotkeyMap();
            public PopupSettings Popup { get; set; } = new PopupSettings();

            public static Config Default() => new Config();

            public class HotkeyMap
            {
                public string PlayPause { get; set; } = "Ctrl+Up";
                public string Next { get; set; } = "Ctrl+Right";
                public string Previous { get; set; } = "Ctrl+Left";
                public string Stop { get; set; } = "Ctrl+Down";
            }

            public class PopupSettings
            {
                public bool Enabled { get; set; } = true;
                public int DurationMs { get; set; } = 1600;
                public int FadeSpeedMs { get; set; } = 20;
            }
        }
    }
}
