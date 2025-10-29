# SpotifyController

A lightweight Windows application to control Spotify using custom hotkeys, with a popup notification for track changes. Fully configurable via a JSON config file and supports automatic startup.

## Todo

- Config file hot-reload — changes apply without restarting the app.

## Features

* Control Spotify via global hotkeys: Play/Pause, Next, Previous, Stop.
* Popup notifications showing the current track when changing songs.
* Dynamic configuration via `config.json` (hotkeys, popup duration, fade speed, enabled/disabled).
* Optional startup on Windows login.

## Installation

1. **Download/Build the app**
   Compile the `SpotifyController` C# project or download the prebuilt `.exe`.

2. **Place the `.exe` somewhere convenient**, e.g., `C:\Program Files\SpotifyController`.

3. **Optional: Add to Windows Startup**

   * Shortcut method:

     1. Press `Win+R` → `shell:startup`
     2. Copy a shortcut to `SpotifyController.exe` into the Startup folder.

## Configuration

The app uses `config.json` in the `~AppData~\Local\BjornBEs\SpotifyController` folder.
If it does not exist, a default file is created on first run.

**Example `config.json`:**

```json
{
  "Hotkeys": {
    "PlayPause": "Ctrl+Up",
    "Next": "Ctrl+Right",
    "Previous": "Ctrl+Left",
    "Stop": "Ctrl+Down"
  },
  "Popup": {
    "Enabled": true,
    "DurationMs": 1600,
    "FadeSpeedMs": 20
  }
}
```

* **Hotkeys**: Supports `Ctrl`, `Alt`, `Shift`, letters, numbers.
* **Popup.Enabled**: Enable or disable the track notification popup.
* **Popup.DurationMs**: How long the popup stays visible (in milliseconds).
* **Popup.FadeSpeedMs**: The speed of fade in/out animation (lower is faster).

## Usage

* Run the application. It will appear in the system tray.
* Use your configured hotkeys to control Spotify.
* A popup will appear showing the current track when skipping songs.

## Requirements

* Windows 10 or later
* .NET 6.0+ runtime

## License

MIT License – free to use, modify, and distribute.
