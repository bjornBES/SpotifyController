using System;
using System.Drawing;
using System.Windows.Forms;

namespace SpotifyController
{
    public class SongInfoForm : Form
    {
        private PictureBox albumArt;
        private Label titleLabel;
        private Label artistLabel;
        private Label albumLabel;
        private Label durationLabel;

        public SongInfoForm(string title, string artist, string album, string duration, Image art)
        {
            Text = "Now Playing";
            Size = new Size(400, 200);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            BackColor = Color.FromArgb(30, 30, 30);
            ForeColor = Color.White;

            albumArt = new PictureBox
            {
                Size = new Size(120, 120),
                Location = new Point(20, 20),
                Image = art,
                SizeMode = PictureBoxSizeMode.Zoom
            };

            titleLabel = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(160, 20)
            };

            artistLabel = new Label
            {
                Text = $"Artist: {artist}",
                Font = new Font("Segoe UI", 10),
                AutoSize = true,
                Location = new Point(160, 55)
            };

            albumLabel = new Label
            {
                Text = $"Album: {album}",
                Font = new Font("Segoe UI", 10),
                AutoSize = true,
                Location = new Point(160, 80)
            };

            durationLabel = new Label
            {
                Text = $"Duration: {duration}",
                Font = new Font("Segoe UI", 10),
                AutoSize = true,
                Location = new Point(160, 105)
            };

            Controls.Add(albumArt);
            Controls.Add(titleLabel);
            Controls.Add(artistLabel);
            Controls.Add(albumLabel);
            Controls.Add(durationLabel);
        }
    }
}
