using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Ognia.Wpf.Services;

/// <summary>
/// Registers global Win32 hotkeys for the hardware media keys
/// (Play/Pause, Next, Previous, Stop) and dispatches them to a callback.
/// Works in unpackaged WPF; no COM/WinRT required.
/// </summary>
public sealed class MediaKeyService : IDisposable
{
    public static MediaKeyService Instance { get; } = new();

    private const int WM_HOTKEY = 0x0312;

    private const int VK_MEDIA_NEXT_TRACK = 0xB0;
    private const int VK_MEDIA_PREV_TRACK = 0xB1;
    private const int VK_MEDIA_STOP = 0xB2;
    private const int VK_MEDIA_PLAY_PAUSE = 0xB3;

    private const int VK_VOLUME_MUTE = 0xAD;
    private const int VK_VOLUME_DOWN = 0xAE;
    private const int VK_VOLUME_UP = 0xAF;

    private const int HotkeyVolMute = 0xA104;
    private const int HotkeyVolDown = 0xA105;
    private const int HotkeyVolUp = 0xA106;

    // Arbitrary unique IDs in the app-global hotkey space.
    private const int HotkeyNext = 0xA100;
    private const int HotkeyPrev = 0xA101;
    private const int HotkeyStop = 0xA102;
    private const int HotkeyPlayPause = 0xA103;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private HwndSource? _source;
    private IntPtr _hwnd = IntPtr.Zero;
    private bool _registered;

    private MediaKeyService() { }

    /// <summary>Raised on the UI thread when a media key is pressed.</summary>
    public event Action<MediaKey>? KeyPressed;

    public enum MediaKey { 
        PlayPause, 
        Next, 
        Previous, 
        Stop, 
        VolumeMute, 
        VolumeDown, 
        VolumeUp 
    }

    /// <summary>
    /// Hooks the specified window handle. Call after the window has an HWND
    /// (e.g. from OnSourceInitialized).
    /// </summary>
    public void Attach(IntPtr hwnd)
    {
        if (_registered || hwnd == IntPtr.Zero) return;

        _hwnd = hwnd;
        _source = HwndSource.FromHwnd(hwnd);
        _source?.AddHook(WndProc);

        // fsModifiers = 0 (no modifier); these are dedicated keys.
        RegisterHotKey(hwnd, HotkeyPlayPause, 0, VK_MEDIA_PLAY_PAUSE);
        RegisterHotKey(hwnd, HotkeyNext, 0, VK_MEDIA_NEXT_TRACK);
        RegisterHotKey(hwnd, HotkeyPrev, 0, VK_MEDIA_PREV_TRACK);
        RegisterHotKey(hwnd, HotkeyStop, 0, VK_MEDIA_STOP);
        RegisterHotKey(hwnd, HotkeyVolMute, 0, VK_VOLUME_MUTE);
        RegisterHotKey(hwnd, HotkeyVolDown, 0, VK_VOLUME_DOWN);
        RegisterHotKey(hwnd, HotkeyVolUp, 0, VK_VOLUME_UP);

        _registered = true;
    }

    public void Dispose()
    {
        if (!_registered) return;

        try { UnregisterHotKey(_hwnd, HotkeyPlayPause); } catch { }
        try { UnregisterHotKey(_hwnd, HotkeyStop); } catch { }

        try { UnregisterHotKey(_hwnd, HotkeyNext); } catch { }
        try { UnregisterHotKey(_hwnd, HotkeyPrev); } catch { }

        try { UnregisterHotKey(_hwnd, HotkeyVolUp); } catch { }
        try { UnregisterHotKey(_hwnd, HotkeyVolDown); } catch { }

        try { UnregisterHotKey(_hwnd, HotkeyVolMute); } catch { }

        if (_source != null) _source.RemoveHook(WndProc);
        _source = null;
        _hwnd = IntPtr.Zero;
        _registered = false;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WM_HOTKEY) return IntPtr.Zero;

        var id = wParam.ToInt32();
        var key = id switch
        {
            HotkeyPlayPause => MediaKey.PlayPause,
            HotkeyNext => MediaKey.Next,
            HotkeyPrev => MediaKey.Previous,
            HotkeyStop => MediaKey.Stop,
            HotkeyVolMute => MediaKey.VolumeMute,
            HotkeyVolDown => MediaKey.VolumeDown,
            HotkeyVolUp => MediaKey.VolumeUp,
            _ => (MediaKey?)null,
        };

        if (key is null) return IntPtr.Zero;

        KeyPressed?.Invoke(key.Value);
        handled = true;
        return IntPtr.Zero;
    }
}