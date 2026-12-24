using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Windows.Media.Control;
using Windows.System.Power;

namespace MyNotch;

public partial class MainWindow : Window
{
    private GlobalSystemMediaTransportControlsSessionManager? media;
    private static readonly HttpClient Web = new() { Timeout = TimeSpan.FromSeconds(10) };
    private List<(TimeSpan Time, string Text)> lines = new();
    private string currentSong = "";
    private bool busy;

    public MainWindow()
    {
        InitializeComponent();

        // Place the window at the top centre of the main screen
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2;
        Top = 0;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        timer.Tick += (_, _) => Refresh();
        timer.Start();
    }

    // Runs twice a second: time, battery, song and current lyric line
    private async void Refresh()
    {
        Status.Text = $"{DateTime.Now:hh:mm tt}   |   {PowerManager.RemainingChargePercent}%";
        if (busy) return;
        busy = true;
        try
        {
            media ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            var session = media.GetCurrentSession();
            if (session == null) { Clear(); return; }

            var info = await session.TryGetMediaPropertiesAsync();
            var song = $"{info.Title} - {info.Artist}";
            if (song != currentSong)
            {
                currentSong = song;
                Song.Text = song;
                Art.Source = null;
                lines = new();
                Lyric.Text = "";
                _ = LoadLyrics(info.Title, info.Artist, song);
            }

            if (Art.Source == null && info.Thumbnail != null)
                await LoadArt(info.Thumbnail);

            ShowLyric(session);
        }
        catch (Exception)
        {
            Clear();
        }
        finally
        {
            busy = false;
        }
    }

    private void Clear()
    {
        currentSong = "";
        Song.Text = "No music";
        Lyric.Text = "";
        Art.Source = null;
        lines = new();
    }

    private async Task LoadArt(Windows.Storage.Streams.IRandomAccessStreamReference thumbnail)
    {
        using var source = await thumbnail.OpenReadAsync();
        var memory = new MemoryStream();
        await source.AsStreamForRead().CopyToAsync(memory);
        memory.Position = 0;

        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = memory;
        image.EndInit();
        Art.Source = image;
    }

    // Gets time-synced lyrics from lrclib.net
    private async Task LoadLyrics(string title, string artist, string song)
    {
        try
        {
            var url = "https://lrclib.net/api/search?track_name=" + Uri.EscapeDataString(title)
                      + "&artist_name=" + Uri.EscapeDataString(artist);
            using var json = JsonDocument.Parse(await Web.GetStringAsync(url));

            foreach (var item in json.RootElement.EnumerateArray())
            {
                if (!item.TryGetProperty("syncedLyrics", out var synced)
                    || synced.ValueKind != JsonValueKind.String) continue;

                var found = new List<(TimeSpan, string)>();
                foreach (Match m in Regex.Matches(synced.GetString()!, @"\[(\d+):(\d+(?:\.\d+)?)\](.*)"))
                {
                    var time = TimeSpan.FromMinutes(int.Parse(m.Groups[1].Value))
                             + TimeSpan.FromSeconds(double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture));
                    found.Add((time, m.Groups[3].Value.Trim()));
                }

                if (song == currentSong) lines = found;
                return;
            }
            if (song == currentSong) Lyric.Text = "Lyrics not found";
        }
        catch (Exception)
        {
            if (song == currentSong) Lyric.Text = "Lyrics not available";
        }
    }

    private void ShowLyric(GlobalSystemMediaTransportControlsSession session)
    {
        if (lines.Count == 0) return;

        var timeline = session.GetTimelineProperties();
        var position = timeline.Position;
        if (session.GetPlaybackInfo().PlaybackStatus ==
            GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
            position += DateTimeOffset.Now - timeline.LastUpdatedTime;

        var text = "";
        foreach (var line in lines)
        {
            if (line.Time > position) break;
            text = line.Text;
        }
        Lyric.Text = text;
    }

    private async void Prev_Click(object sender, RoutedEventArgs e)
    {
        var s = media?.GetCurrentSession();
        if (s != null) await s.TrySkipPreviousAsync();
    }

    private async void Play_Click(object sender, RoutedEventArgs e)
    {
        var s = media?.GetCurrentSession();
        if (s != null) await s.TryTogglePlayPauseAsync();
    }

    private async void Next_Click(object sender, RoutedEventArgs e)
    {
        var s = media?.GetCurrentSession();
        if (s != null) await s.TrySkipNextAsync();
    }

    private void Notch_MouseEnter(object sender, MouseEventArgs e)
    {
        Resize(380, 310);
        LoadSliders();

        // Breathing: fade the glow in and out until the mouse leaves
        var breathe = new DoubleAnimation(0.2, 0.9, TimeSpan.FromSeconds(1.2))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        Glow.BeginAnimation(OpacityProperty, breathe);
    }

    private void Notch_MouseLeave(object sender, MouseEventArgs e)
    {
        Resize(180, 32);
        Glow.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(300)));
    }

    private void Resize(double width, double height)
    {
        var time = TimeSpan.FromMilliseconds(200);
        var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };

        Notch.BeginAnimation(WidthProperty, new DoubleAnimation(width, time) { EasingFunction = ease });
        Notch.BeginAnimation(HeightProperty, new DoubleAnimation(height, time) { EasingFunction = ease });
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();
}
