using System.Runtime.InteropServices;
using Avalonia.Input;

namespace VRCDollyManager.Services.Hotkeys;

/// <summary>
/// Global hotkey capture on X11 via XGrabKey, with a dedicated event-loop thread.
/// </summary>
internal sealed class X11GlobalHotkeyListener : IGlobalHotkeyListener
{
    private const int KeyPress = 2;
    private const int ClientMessage = 33;
    private const int GrabModeAsync = 1;

    private const uint ShiftMask = 1 << 0;
    private const uint LockMask = 1 << 1;
    private const uint ControlMask = 1 << 2;
    private const uint Mod1Mask = 1 << 3;   // Alt
    private const uint Mod2Mask = 1 << 4;   // NumLock
    private const uint Mod4Mask = 1 << 6;   // Super/Win

    private readonly object _sync = new();

    private nint _display = nint.Zero;
    private nint _root = nint.Zero;
    private Thread? _thread;
    private volatile bool _running;

    private Key _key = Key.None;
    private uint _modifiers;
    private uint _keycode;
    private uint _x11Modifiers;

    public string Name => "x11-xgrabkey";

    public event EventHandler? HotkeyPressed;

    public bool Enabled { get; set; }

    public void Start()
    {
        _display = XOpenDisplay(nint.Zero);
        if (_display == nint.Zero)
            return; // Headless or Wayland-only session; grabs are unavailable.

        _root = XRootWindow(_display, XDefaultScreen(_display));
        ReapplyGrabs();

        _running = true;
        _thread = new Thread(EventLoop) { IsBackground = true, Name = "x11-hotkey" };
        _thread.Start();
    }

    public void Update(Key key, uint modifiers)
    {
        lock (_sync)
        {
            _key = key;
            _modifiers = modifiers;
            ReapplyGrabs();
        }
    }

    public void Dispose()
    {
        if (_display == nint.Zero)
            return;

        _running = false;
        WakeUp();
        _thread?.Join(TimeSpan.FromMilliseconds(500));

        lock (_sync)
        {
            UngrabCurrent();
        }

        XCloseDisplay(_display);
        _display = nint.Zero;
    }

    private void EventLoop()
    {
        while (_running)
        {
            XNextEvent(_display, out var ev);
            if (!_running)
                break; // Woken by the ClientMessage sent from Dispose.

            if (ev.type == KeyPress && Enabled)
            {
                lock (_sync)
                {
                    if (_keycode != 0 && ev.keycode == _keycode && MatchesModifiers(ev.state))
                        HotkeyPressed?.Invoke(this, EventArgs.Empty);
                }
            }
        }
    }

    private bool MatchesModifiers(uint state)
    {
        // Ignore Lock/NumLock bits; compare the modifiers the user bound.
        const uint relevant = ShiftMask | ControlMask | Mod1Mask | Mod4Mask;
        return (state & relevant) == (_x11Modifiers & relevant);
    }

    private void ReapplyGrabs()
    {
        if (_display == nint.Zero)
            return;

        UngrabCurrent();

        var keysym = KeyToKeysym(_key);
        if (_key == Key.None || keysym == nuint.Zero)
        {
            _keycode = 0;
            return;
        }

        _keycode = XKeysymToKeycode(_display, keysym);
        if (_keycode == 0)
        {
            _keycode = 0;
            return;
        }

        _x11Modifiers = 0;
        if ((_modifiers & KeypressWatcherService.MOD_SHIFT) != 0) _x11Modifiers |= ShiftMask;
        if ((_modifiers & KeypressWatcherService.MOD_CONTROL) != 0) _x11Modifiers |= ControlMask;
        if ((_modifiers & KeypressWatcherService.MOD_ALT) != 0) _x11Modifiers |= Mod1Mask;
        if ((_modifiers & KeypressWatcherService.MOD_WIN) != 0) _x11Modifiers |= Mod4Mask;

        // Grab every Lock/NumLock combination so the hotkey fires with any lock state.
        uint[] lockBits = [0, LockMask, Mod2Mask, LockMask | Mod2Mask];
        foreach (var mask in lockBits)
            XGrabKey(_display, (int)_keycode, _x11Modifiers | mask, _root, true, GrabModeAsync, GrabModeAsync);

        XSync(_display, false);
    }

    private void UngrabCurrent()
    {
        if (_display == nint.Zero || _keycode == 0)
            return;

        uint[] lockBits = [0, LockMask, Mod2Mask, LockMask | Mod2Mask];
        foreach (var mask in lockBits)
            XUngrabKey(_display, (int)_keycode, _x11Modifiers | mask, _root);

        _keycode = 0;
    }

    private void WakeUp()
    {
        var ev = new XKeyEvent { type = ClientMessage, window = _root };
        XSendEvent(_display, _root, false, nuint.Zero, ref ev);
        XSync(_display, false);
    }

    private static nuint KeyToKeysym(Key key) => key switch
    {
        >= Key.A and <= Key.Z => (nuint)(uint)('A' + (key - Key.A)),
        >= Key.D0 and <= Key.D9 => (nuint)(uint)('0' + (key - Key.D0)),
        >= Key.F1 and <= Key.F12 => (nuint)(0xFFBE + (key - Key.F1)),
        Key.Space => 0x20,
        Key.Enter => 0xFF0D,
        Key.Tab => 0xFF09,
        Key.Escape => 0xFF1B,
        Key.Back => 0xFF08,
        Key.Insert => 0xFF63,
        Key.Delete => 0xFFFF,
        Key.Home => 0xFF50,
        Key.End => 0xFF57,
        Key.PageUp => 0xFF55,
        Key.PageDown => 0xFF56,
        Key.Up => 0xFF52,
        Key.Down => 0xFF54,
        Key.Left => 0xFF51,
        Key.Right => 0xFF53,
        _ => nuint.Zero
    };

    [StructLayout(LayoutKind.Sequential)]
    private struct XKeyEvent
    {
        public int type;
        public nuint serial;
        public int send_event;
        public nint display;
        public nint window;
        public nint root;
        public nint subwindow;
        public nuint time;
        public int x;
        public int y;
        public int x_root;
        public int y_root;
        public uint state;
        public uint keycode;
        public int same_screen;
    }

    [DllImport("libX11.so.6")]
    private static extern nint XOpenDisplay(nint displayName);

    [DllImport("libX11.so.6")]
    private static extern int XDefaultScreen(nint display);

    [DllImport("libX11.so.6")]
    private static extern nint XRootWindow(nint display, int screen);

    [DllImport("libX11.so.6")]
    private static extern uint XKeysymToKeycode(nint display, nuint keysym);

    [DllImport("libX11.so.6")]
    private static extern int XGrabKey(nint display, int keycode, uint modifiers, nint window,
        [MarshalAs(UnmanagedType.Bool)] bool ownerEvents, int pointerMode, int keyboardMode);

    [DllImport("libX11.so.6")]
    private static extern int XUngrabKey(nint display, int keycode, uint modifiers, nint window);

    [DllImport("libX11.so.6")]
    private static extern int XNextEvent(nint display, out XKeyEvent eventReturn);

    [DllImport("libX11.so.6")]
    private static extern int XSendEvent(nint display, nint window,
        [MarshalAs(UnmanagedType.Bool)] bool propagate, nuint eventMask, ref XKeyEvent eventSend);

    [DllImport("libX11.so.6")]
    private static extern int XSync(nint display, [MarshalAs(UnmanagedType.Bool)] bool discard);

    [DllImport("libX11.so.6")]
    private static extern int XCloseDisplay(nint display);
}
