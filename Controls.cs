using System;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows;

namespace MyNotch;

// Volume, brightness and settings
public partial class MainWindow
{
    private bool loadingSliders;

    // Show the current values when the notch opens
    private void LoadSliders()
    {
        loadingSliders = true;
        try
        {
            Speaker().GetMasterVolumeLevelScalar(out float level);
            VolumeSlider.Value = level * 100;
        }
        catch (Exception) { VolumeSlider.IsEnabled = false; }

        try
        {
            using var search = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM WmiMonitorBrightness");
            foreach (ManagementObject screen in search.Get())
                BrightnessSlider.Value = Convert.ToDouble(screen["CurrentBrightness"]);
        }
        catch (Exception) { BrightnessSlider.IsEnabled = false; }
        loadingSliders = false;
    }

    private void Volume_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (loadingSliders) return;
        try
        {
            var context = Guid.Empty;
            Speaker().SetMasterVolumeLevelScalar((float)(e.NewValue / 100), ref context);
        }
        catch (Exception) { }
    }

    private void Brightness_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (loadingSliders) return;
        try
        {
            using var search = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM WmiMonitorBrightnessMethods");
            foreach (ManagementObject screen in search.Get())
                screen.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, (byte)e.NewValue });
        }
        catch (Exception) { }
    }

    private void Settings_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("ms-settings:") { UseShellExecute = true });

    // Windows Core Audio (default speaker)
    private static IAudioEndpointVolume Speaker()
    {
        var devices = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        devices.GetDefaultAudioEndpoint(0, 1, out IMMDevice device);
        var id = typeof(IAudioEndpointVolume).GUID;
        device.Activate(ref id, 23, IntPtr.Zero, out object volume);
        return (IAudioEndpointVolume)volume;
    }
}

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MMDeviceEnumerator { }

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator
{
    void EnumAudioEndpoints(int flow, int state, out IntPtr devices);
    void GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
}

[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice
{
    void Activate(ref Guid id, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object result);
}

[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolume
{
    void RegisterControlChangeNotify(IntPtr callback);
    void UnregisterControlChangeNotify(IntPtr callback);
    void GetChannelCount(out uint count);
    void SetMasterVolumeLevel(float decibels, ref Guid context);
    void SetMasterVolumeLevelScalar(float level, ref Guid context);
    void GetMasterVolumeLevel(out float decibels);
    void GetMasterVolumeLevelScalar(out float level);
}
