using SpotifyAPI.Web;
using SpotifyAPI.Web.Auth;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SpotifyController
{
    partial class Program
    {
        public static class SpotifyService
        {
            private static SpotifyClient client;
            private static PKCETokenResponse tokenResponse;
            private static PKCEAuthenticator authenticator;

            private const string clientId = "8f18c43fc0794e19a12775b2ab3de51e";
            private static EmbedIOAuthServer server = null;
            private static readonly string redirectUri = "http://127.0.0.1:5543/callback";

            public static bool IsAuthorized => client != null;

            public static async Task<bool> EnsureAuthorized(Config config)
            {
                if (client != null)
                    return true;

                if (!string.IsNullOrEmpty(config.SpotifyAccessToken) && config.TokenExpiry > DateTime.UtcNow)
                {
                    authenticator = new PKCEAuthenticator(clientId, new PKCETokenResponse
                    {
                        AccessToken = config.SpotifyAccessToken,
                        RefreshToken = config.SpotifyRefreshToken,
                        ExpiresIn = (int)(config.TokenExpiry - DateTime.UtcNow).TotalSeconds
                    });
                    SpotifyClientConfig clientConfig = SpotifyClientConfig.CreateDefault().WithAuthenticator(authenticator);
                    client = new SpotifyClient(clientConfig);
                    return true;
                }

                return await Login(config);
            }

            public static async Task<bool> Login(Config config)
            {
                var (verifier, challenge) = PKCEUtil.GenerateCodes();
                server = new EmbedIOAuthServer(new Uri(redirectUri), 5543);
                await server.Start();

                server.AuthorizationCodeReceived += async (sender, response) =>
                {
                    await server.Stop();
                    var initialResponse = await new OAuthClient().RequestToken(
                        new PKCETokenRequest(clientId, response.Code, new Uri(redirectUri), verifier)
                    );

                    tokenResponse = initialResponse;
                    authenticator = new PKCEAuthenticator(clientId, tokenResponse);
                    SpotifyClientConfig clientConfig = SpotifyClientConfig.CreateDefault().WithAuthenticator(authenticator);
                    client = new SpotifyClient(clientConfig);

                    // Save tokens
                    config.SpotifyAccessToken = tokenResponse.AccessToken;
                    config.SpotifyRefreshToken = tokenResponse.RefreshToken;
                    config.TokenExpiry = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn);
                    ConfigManager.Save(config);

                    trayIcon.ShowBalloonTip(50, "Spotify Controller", "Spotify login successful!", ToolTipIcon.None);
                };

                var request = new LoginRequest(server.BaseUri, clientId, LoginRequest.ResponseType.Code)
                {
                    Scope = new[] {
                    Scopes.UserReadCurrentlyPlaying,
                    Scopes.UserReadPlaybackState,
                    Scopes.UserModifyPlaybackState
                },
                    CodeChallenge = challenge,
                    CodeChallengeMethod = "S256"
                };

                var uri = request.ToUri();
                Process.Start(new ProcessStartInfo(uri.ToString()) { UseShellExecute = true });

                return true;
            }

            public static async Task<string> GetCurrentTrack()
            {
                if (client == null)
                    return "Not logged in";

                var playback = await client.Player.GetCurrentPlayback();
                if (playback?.Item is FullTrack track)
                {
                    return $"{string.Join(", ", track.Artists.Select(a => a.Name))} - {track.Name}";
                }

                return "No track playing";
            }

            private static async Task<System.Drawing.Image> DownloadImageAsync(string url)
            {
                using (var client = new HttpClient())
                using (var stream = await client.GetStreamAsync(url))
                {
                    return System.Drawing.Image.FromStream(stream);
                }
            }

            public static async Task<(string Title, string Artist, string Album, string Duration, System.Drawing.Image AlbumArt)> GetPlayingTrackAsync()
            {
                if (client == null)
                    throw new InvalidOperationException("Spotify client not initialized. Call EnsureAuthorized() first.");

                try
                {
                    var playback = await client.Player.GetCurrentPlayback();
                    if (playback?.Item is FullTrack track)
                    {
                        string title = track.Name;
                        string artist = string.Join(", ", track.Artists.Select(a => a.Name));
                        string album = track.Album.Name;
                        string duration = $"{TimeSpan.FromMilliseconds(track.DurationMs):mm\\:ss}";
                        System.Drawing.Image albumArt = null;

                        if (track.Album.Images != null && track.Album.Images.Count > 0)
                        {
                            var bestImage = track.Album.Images.First(); // largest usually first
                            albumArt = await DownloadImageAsync(bestImage.Url);
                        }

                        return (title, artist, album, duration, albumArt);
                    }

                    return ("No track playing", "", "", "", null);
                }
                catch (APIUnauthorizedException)
                {
                    // Token expired — try refreshing
                    if (authenticator != null)
                    {
                        // TODO
                        throw;
                        /*
                        var newToken = await authenticator..RefreshToken(tokenResponse.RefreshToken);
                        tokenResponse = newToken;
                        config.SpotifyAccessToken = tokenResponse.AccessToken;
                        config.TokenExpiry = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn);
                        ConfigManager.Save(config);

                        var clientConfig = SpotifyClientConfig.CreateDefault().WithAuthenticator(authenticator);
                        client = new SpotifyClient(clientConfig);

                        return await GetPlayingTrackAsync(); // retry
                         */
                    }

                    throw;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[SpotifyService] GetPlayingTrackAsync failed: {ex.Message}");
                    return ("Error retrieving track", "", "", "", null);
                }
            }


        }
    }
}
