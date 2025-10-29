using System;
using System.IO;
using System.Text.Json;

namespace SpotifyController
{
    public static class ConfigManager
    {
        public static string ConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SpotifyController",
            "config.json"
        );

        public static Config Load()
        {
            if (!File.Exists(ConfigPath))
                return new Config();

            string json = File.ReadAllText(ConfigPath);
            Config config = JsonSerializer.Deserialize<Config>(json);

            // Decrypt tokens
            config.SpotifyAccessToken = Crypto.Decrypt(config.SpotifyAccessToken);
            config.SpotifyRefreshToken = Crypto.Decrypt(config.SpotifyRefreshToken);

            return config;
        }

        public static void Save(Config config)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));

            // Encrypt before writing
            string accessToken = Crypto.Encrypt(config.SpotifyAccessToken);
            string refreshToken = Crypto.Encrypt(config.SpotifyRefreshToken);

            var safeCopy = new Config
            {
                Hotkeys = config.Hotkeys,
                Popup = config.Popup,
                FirstTimeRunApp = config.FirstTimeRunApp,
                SpotifyAccessToken = accessToken,
                SpotifyRefreshToken = refreshToken,
                TokenExpiry = config.TokenExpiry
            };

            string json = JsonSerializer.Serialize(safeCopy, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigPath, json);
        }
    }
}
