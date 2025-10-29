using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TrackBar;

namespace SpotifyController
{
    internal static partial class Program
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
        public static Config config;
        private static MessageWindow messageWindow;
        private static readonly object popupLock = new object();
        private static FileSystemWatcher configWatcher;
        private static ToolStripButton removeFromStartButton;
        private static ToolStripButton addToStartButton;
        private static ToolStripButton loginToSpotifyButton;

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

            if (!StartupHelper.IsInStartup() && config.FirstTimeRunApp)
            {
                StartupHelper.AddToStartup();
            }
            if (config.FirstTimeRunApp)
            {
                config.FirstTimeRunApp = false;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            trayIcon = new NotifyIcon
            {
                Text = "Spotify Controller",
                Icon = SystemIcons.Application,
                Visible = true,
                ContextMenuStrip = new ContextMenuStrip()
            };

#if DEBUG
            trayIcon.ContextMenuStrip.Items.Add(new ToolStripTextBox() { Text = "== DEBUG =="});
#endif
            loginToSpotifyButton = new ToolStripButton() { Text = "Login To Spotify" }.Also((item) => item.Click += (s, e) => LoginSpotify());
            trayIcon.ContextMenuStrip.Items.Add(loginToSpotifyButton);

            trayIcon.ContextMenuStrip.Items.Add(new ToolStripSeparator());

            removeFromStartButton = new ToolStripButton() { Text = "Remove From Startup" }.Also((item) => item.Click += (s, e) => RemoveFromStartUpTaryClick());
            trayIcon.ContextMenuStrip.Items.Add(removeFromStartButton);
            addToStartButton = new ToolStripButton() { Text = "Add To Startup" }.Also((item) => item.Click += (s, e) => AddToStartUpTaryClick());
            trayIcon.ContextMenuStrip.Items.Add(addToStartButton);

            trayIcon.ContextMenuStrip.Items.Add(new ToolStripSeparator());

            trayIcon.ContextMenuStrip.Items.Add(new ToolStripButton() { Text = "Reload" }.Also((item) => item.Click += (s, e) => Reload()));
            trayIcon.ContextMenuStrip.Items.Add(new ToolStripButton() { Text = "Exit" }.Also((item) => item.Click += (s, e) => Application.Exit()));

            if (StartupHelper.IsInStartup())
            {
                removeFromStartButton.Available = false;
            }
            else
            {
                addToStartButton.Available = false;
            }

            messageWindow = new MessageWindow();
            RegisterHotkeys(messageWindow.Handle);

            popup = new PopupForm();
            popup.Opacity = 0;    // make invisible
            popup.Show();          // forces handle creation
            popup.Hide();          // hide immediately

            trayIcon.ShowBalloonTip(300, "Spotify Controller",
                "Ready!\nUse your configured hotkeys to control Spotify.", ToolTipIcon.None);

            // Setup config watcher
            configWatcher = new FileSystemWatcher(Path.GetDirectoryName(ConfigPath), "config.json")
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

        static bool HasInternetAccess()
        {
            try
            {
                Ping myPing = new Ping();
                string host = "google.com";
                byte[] buffer = new byte[32];
                int timeout = 1000;
                PingOptions pingOptions = new PingOptions();
                PingReply reply = myPing.Send(host, timeout, buffer, pingOptions);
                return (reply.Status == IPStatus.Success);
            }
            catch (Exception)
            {
                return false;
            }
        }

        static void RemoveFromStartUpTaryClick()
        {
            StartupHelper.RemoveFromStartup();
            removeFromStartButton.Available = false;
            addToStartButton.Available = true;
            trayIcon.Text = "Spotify Controller";
        }
        static void AddToStartUpTaryClick()
        {
            StartupHelper.AddToStartup();
            removeFromStartButton.Available = true;
            addToStartButton.Available = false;
            trayIcon.Text = "Spotify Controller";
        }

        static void Reload()
        {
            Task.Delay(200).ContinueWith(_ =>
            {
                try
                {
                    LoadConfig();
                    trayIcon.ShowBalloonTip(200, "Spotify Controller", "🔄 Config reloaded!", ToolTipIcon.Info);
                    UnregisterHotkeys(messageWindow.Handle);
                    RegisterHotkeys(messageWindow.Handle);
                }
                catch { }
            });
        }

        // ===== Spotify API =====

        private static void LoginSpotify()
        {
            SpotifyService.Login(config).GetAwaiter().GetResult();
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
            if (!HasInternetAccess())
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
            }
            else
            {
                return SpotifyService.GetCurrentTrack().GetAwaiter().GetResult();
            }
            return "Spotify";
        }

        // ===== POPUP SYSTEM =====
        private static void ShowPopup(string action, string track)
        {
            if (!config.Popup.Enabled || track == "Advertising") return;

            if (popup.IsHandleCreated)
            {
                if (HasInternetAccess())
                {
                    var trackInfo = SpotifyService.GetPlayingTrackAsync().GetAwaiter().GetResult();
                    popup.ShowTrack(
                        "Now Playing",
                        trackInfo.Title,
                        config.Popup.DurationMs,
                        config.Popup.FadeSpeedMs,
                        trackInfo.Artist,
                        trackInfo.Album,
                        trackInfo.Duration,
                        trackInfo.AlbumArt
                    );
                }
                else
                {
                    popup.Invoke(new Action(() =>
                        popup.ShowTrack(action, track, config.Popup.DurationMs, config.Popup.FadeSpeedMs)));
                }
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

    }
}
