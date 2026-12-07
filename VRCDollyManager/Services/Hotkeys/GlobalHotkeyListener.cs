using Avalonia.Input;

namespace VRCDollyManager.Services.Hotkeys;

/// <summary>
/// Platform implementation of global hotkey capture.
/// </summary>
internal interface IGlobalHotkeyListener : IDisposable
{
    string Name { get; }

    event EventHandler? HotkeyPressed;

    bool Enabled { get; set; }

    void Start();

    void Update(Key key, uint modifiers);
}

internal static class GlobalHotkeyListener
{
    public static IGlobalHotkeyListener Create()
    {
        if (OperatingSystem.IsWindows())
            return new WindowsGlobalHotkeyListener();

        if (OperatingSystem.IsLinux() && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")))
            return new X11GlobalHotkeyListener();

        // Wayland (and other platforms) do not support global keyboard grabs.
        return new NullGlobalHotkeyListener();
    }
}

internal sealed class NullGlobalHotkeyListener : IGlobalHotkeyListener
{
    public string Name => "none";
    public event EventHandler? HotkeyPressed
    {
        add { }
        remove { }
    }

    public bool Enabled { get; set; }
    public void Start() { }
    public void Update(Key key, uint modifiers) { }
    public void Dispose() { }
}
