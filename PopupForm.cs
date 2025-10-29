using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SpotifyController
{
    public class PopupForm : Form
    {
        private readonly Label label;
        private CancellationTokenSource fadeCts;

        // store info about current track
        private string currentTitle;
        private string currentArtist;
        private string currentAlbum;
        private string currentDuration;
        private Image currentArt;

        public PopupForm()
        {
            // existing setup...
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

            Click += PopupClicked;
            label.Click += PopupClicked; // also capture clicks on the text
        }

        private void PopupClicked(object sender, EventArgs e)
        {
            if (Program.config.Popup.EnableTrackInfo)
            {
                // open the info form
                var infoForm = new SongInfoForm(currentTitle, currentArtist, currentAlbum, currentDuration, currentArt);
                infoForm.Show();
                this.SafeInvoke(Hide);
            }
        }

        public void ShowTrack(string action, string track, int durationMs, int fadeSpeedMs,
                              string artist = "", string album = "", string duration = "", Image art = null)
        {
            fadeCts?.Cancel();
            fadeCts = new CancellationTokenSource();
            CancellationToken token = fadeCts.Token;

            currentTitle = track;
            currentArtist = artist;
            currentAlbum = album;
            currentDuration = duration;
            currentArt = art;

            if (label.InvokeRequired)
            {
                label.Invoke(new Action(() => label.Text = $"{action}\n{track}"));
            }
            else
            {
                label.Text = $"{action}\n{track}";
            }
            if (!Visible) this.SafeInvoke(Show);

            Task.Run(async () =>
            {
                try
                {
                    for (double i = 0; i <= 1 && !token.IsCancellationRequested; i += 0.1)
                    {
                        Invoke(new Action(() => Opacity = i));
                        await Task.Delay(fadeSpeedMs, token);
                    }

                    await Task.Delay(durationMs, token);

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
}
