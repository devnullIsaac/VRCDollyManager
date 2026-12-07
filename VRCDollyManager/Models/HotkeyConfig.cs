using Avalonia.Input;

namespace VRCDollyManager.Models;

public class HotkeyConfig
{
    public Key Key { get; set; }
    public uint Modifiers { get; set; }
    public bool Enabled { get; set; } = false;
}
