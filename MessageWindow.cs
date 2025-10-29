using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SpotifyController
{
    internal static partial class Program
    {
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

    }
}
