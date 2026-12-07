using System.Runtime.InteropServices;
using Avalonia.Input;

namespace VRCDollyManager.Services.Hotkeys;

/// <summary>
/// Global hotkey capture via a Win32 low-level keyboard hook (WH_KEYBOARD_LL).
/// </summary>
internal sealed class WindowsGlobalHotkeyListener : IGlobalHotkeyListener
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    private const int VK_SHIFT = 0x10;
    private const int VK_CONTROL = 0x11;
    private const int VK_MENU = 0x12;
    private const int VK_LWIN = 0x5B;
    private const int VK_RWIN = 0x5C;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    private readonly LowLevelKeyboardProc _proc;
    private IntPtr _hook = IntPtr.Zero;

    private Key _key = Key.None;
    private uint _modifiers;

    public string Name => "win32-low-level-hook";

    public event EventHandler? HotkeyPressed;

    public bool Enabled { get; set; }

    public WindowsGlobalHotkeyListener()
    {
        _proc = HookCallback;
    }

    public void Start()
    {
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);

        if (_hook == IntPtr.Zero)
            throw new InvalidOperationException("Failed to set keyboard hook: " + Marshal.GetLastWin32Error());
    }

    public void Update(Key key, uint modifiers)
    {
        _key = key;
        _modifiers = modifiers;
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (Enabled &&
            nCode >= 0 &&
            (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
        {
            var data = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);

            // Win32 virtual-key codes align with Avalonia's Key enum values.
            if (IsHotkeyMatch((Key)data.vkCode))
                HotkeyPressed?.Invoke(this, EventArgs.Empty);
        }

        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private bool IsHotkeyMatch(Key key)
    {
        if (_key == Key.None) return false;

        bool ctrl = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
        bool alt = (GetAsyncKeyState(VK_MENU) & 0x8000) != 0;
        bool shift = (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0;
        bool win = (GetAsyncKeyState(VK_LWIN) & 0x8000) != 0 ||
                   (GetAsyncKeyState(VK_RWIN) & 0x8000) != 0;

        if ((_modifiers & KeypressWatcherService.MOD_CONTROL) != 0 && !ctrl) return false;
        if ((_modifiers & KeypressWatcherService.MOD_ALT) != 0 && !alt) return false;
        if ((_modifiers & KeypressWatcherService.MOD_SHIFT) != 0 && !shift) return false;
        if ((_modifiers & KeypressWatcherService.MOD_WIN) != 0 && !win) return false;

        return key == _key;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public int vkCode;
        public int scanCode;
        public int flags;
        public int time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
}
