using System.Text.Json;
using Avalonia.Input;
using Microsoft.Extensions.Logging;
using VRCDollyManager.Extensions;
using VRCDollyManager.Models;
using VRCDollyManager.Services.Hotkeys;

namespace VRCDollyManager.Services;

public interface IKeypressWatcherService
{
    event EventHandler? OnKeyPress;
    void RegisterHotkey(Key key, uint modifiers, bool save = true);
    void LoadHotkey(Action callback);
    void UnregisterHotkey();
    void Enable();
    void Disable();
    bool IsHotkeySet();
    bool IsEnabled();
    string GetHotkey();
    void Dispose();
}

public class KeypressWatcherService : IKeypressWatcherService
{
    public const uint MOD_NONE    = 0x0000;
    public const uint MOD_ALT     = 0x0001;
    public const uint MOD_CONTROL = 0x0002;
    public const uint MOD_SHIFT   = 0x0004;
    public const uint MOD_WIN     = 0x0008;

    private readonly ILogger<KeypressWatcherService> _logger;
    private readonly string _configPath;
    private readonly IGlobalHotkeyListener _listener;

    private Key _registeredKey = Key.None;
    private uint _registeredModifiers = 0;
    private bool _enabled = false;

    public event EventHandler? OnKeyPress;

    public KeypressWatcherService(ILogger<KeypressWatcherService> logger)
    {
        _logger = logger;
        _configPath = DollyManagerFilePaths.GetVDMConfigPath();
        Directory.CreateDirectory(Path.GetDirectoryName(_configPath)!);

        _listener = GlobalHotkeyListener.Create();
        _listener.HotkeyPressed += (_, __) =>
        {
            _logger.LogInformation("Hotkey pressed");
            OnKeyPress?.Invoke(this, EventArgs.Empty);
        };
        _listener.Start();

        _logger.LogInformation($"KeypressWatcherService initialized and hook active (backend: {_listener.Name})");
        LoadHotkey(() => { }); // Load config on startup
    }

    public void RegisterHotkey(Key key, uint modifiers, bool save = true)
    {
        _registeredKey = key;
        _registeredModifiers = modifiers;
        _listener.Update(key, modifiers);

        _logger.LogInformation($"Registered hotkey {modifiers}+{key}");

        if (save)
        {
            SaveConfig(new HotkeyConfig { Key = key, Modifiers = modifiers, Enabled = _enabled });
        }
    }

    public void LoadHotkey(Action callback)
    {
        if (File.Exists(_configPath))
        {
            var json = File.ReadAllText(_configPath);
            var config = JsonSerializer.Deserialize<HotkeyConfig>(json);

            if (config != null)
            {
                _registeredKey = config.Key;
                _registeredModifiers = config.Modifiers;
                _enabled = config.Enabled; // NEW load enabled state
                _listener.Enabled = _enabled;
                _listener.Update(_registeredKey, _registeredModifiers);
                _logger.LogInformation($"Loaded hotkey {config.Modifiers}+{config.Key}, Enabled={_enabled}");

                OnKeyPress += (_, __) => callback();
            }
        }
    }

    public void UnregisterHotkey()
    {
        _logger.LogInformation("Unregistering hotkey");
        _registeredKey = Key.None;
        _registeredModifiers = 0;
        _listener.Update(Key.None, 0);
        SaveConfig(new HotkeyConfig { Key = Key.None, Modifiers = 0, Enabled = _enabled });
    }

    public void Enable()
    {
        _enabled = true;
        _listener.Enabled = true;
        _logger.LogInformation("Hotkey service enabled");
        SaveConfig(new HotkeyConfig { Key = _registeredKey, Modifiers = _registeredModifiers, Enabled = _enabled });
    }


    public void Disable()
    {
        _enabled = false;
        _listener.Enabled = false;
        _logger.LogInformation("Hotkey service disabled");
        SaveConfig(new HotkeyConfig { Key = _registeredKey, Modifiers = _registeredModifiers, Enabled = _enabled });
    }

    public bool IsHotkeySet() => _registeredKey != Key.None;
    public bool IsEnabled() => _enabled;

    public void Dispose()
    {
        _listener.Dispose();
    }

    private void SaveConfig(HotkeyConfig config)
    {
        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_configPath, json);
    }

    public string GetHotkey()
    {
        if (_registeredKey == Key.None)
            return "Unbound";

        var parts = new List<string>();

        if ((_registeredModifiers & MOD_CONTROL) != 0)
            parts.Add("Ctrl");
        if ((_registeredModifiers & MOD_ALT) != 0)
            parts.Add("Alt");
        if ((_registeredModifiers & MOD_SHIFT) != 0)
            parts.Add("Shift");
        if ((_registeredModifiers & MOD_WIN) != 0)
            parts.Add("Win");

        parts.Add(_registeredKey.ToString());
        if (parts.Count == 1)
        {
            return parts[0];
        }
        return string.Join("+", parts);
    }
}
