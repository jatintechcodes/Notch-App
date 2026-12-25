<img width="1285" height="405" alt="image" src="https://github.com/user-attachments/assets/672df5d8-6fde-4c98-93bf-c91a6427eb8b" />
<img width="1288" height="1011" alt="image" src="https://github.com/user-attachments/assets/7d6e3983-f3e4-48fd-880f-b284040d60a7" />


![MyNotch banner]

# MyNotch

A small notch that sits at the top of your Windows screen and expands when you hover over it.

## Features

- 🕒 Time and battery percentage
- 🎵 Current song with album art and play, pause and skip
- 🎤 Synced lyrics from [LRCLIB](https://lrclib.net), when available
- 🔊 Volume and 🔆 brightness sliders
- ⚙️ Shortcut to Windows Settings
- ✨ Breathing white glow on hover

## Preview

<img src="assets/expanded.svg" alt="Illustration of the expanded notch" width="440">

*Illustration of the layout, not a screenshot.*

## Run it

You need Windows 10 (version 2004 or later) or Windows 11, and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet run
```

Right-click the notch and choose **Exit** to close it.

## Good to know

- Lyrics need internet. The song title and artist are sent to lrclib.net.
- The brightness slider is meant for built-in laptop screens.
- The app is unsigned, so Windows security features may block it.

## Built with

C#, WPF and .NET 10
    
