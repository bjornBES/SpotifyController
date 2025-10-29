using System;

namespace SpotifyController
{
    // ===== CONFIG STRUCTURE =====
    public class Config
    {
        public bool FirstTimeRunApp { get; set; } = true;
        public HotkeyMap Hotkeys { get; set; } = new HotkeyMap();
        public PopupSettings Popup { get; set; } = new PopupSettings();
        public string SpotifyAccessToken { get; set; }
        public string SpotifyRefreshToken { get; set; }
        public DateTime TokenExpiry { get; set; }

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
            public bool EnableTrackInfo { get; set; } = true;
        }
    }
}
