using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using DesktopPet.Models;

namespace DesktopPet.Services;

public enum HotkeyAction
{
    TogglePet,
    NextPet,
    PomodoroToggle,
    MuteReminders,
    ToggleLock,
}

/// <summary>注册可配置的全局快捷键（基于 RegisterHotKey 与窗口消息钩子）。</summary>
public sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModWin = 0x0008;
    private const uint ModNoRepeat = 0x4000;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly SettingsService _settings;
    private readonly Dictionary<int, HotkeyAction> _registered = new();
    private IntPtr _hwnd;
    private HwndSource? _source;
    private int _nextId = 0x3200;

    public Action? TogglePet { get; set; }

    public Action? NextPet { get; set; }

    public Action? PomodoroToggle { get; set; }

    public Action? MuteReminders { get; set; }

    public Action? ToggleLock { get; set; }

    public HotkeyService(SettingsService settings)
    {
        _settings = settings;
    }

    public void Attach(Window window)
    {
        if (_hwnd != IntPtr.Zero)
        {
            return;
        }

        var helper = new WindowInteropHelper(window);
        _hwnd = helper.EnsureHandle();
        _source = HwndSource.FromHwnd(_hwnd);
        _source?.AddHook(WndProc);
        ApplyBindings();
    }

    /// <summary>重新按设置注册所有全局快捷键，返回注册失败（冲突/格式错误）的项目。</summary>
    public IReadOnlyList<string> ApplyBindings()
    {
        UnregisterAll();
        var errors = new List<string>();
        if (_hwnd == IntPtr.Zero)
        {
            return errors;
        }

        foreach (var action in Enum.GetValues<HotkeyAction>())
        {
            var displayName = GetDisplayName(action);
            var binding = GetBinding(action);
            if (!binding.Enabled)
            {
                continue;
            }

            if (!TryParseGesture(binding.Gesture, out var mods, out var vk))
            {
                errors.Add($"{displayName}：快捷键格式无效");
                continue;
            }

            var id = _nextId++;
            if (RegisterHotKey(_hwnd, id, mods | ModNoRepeat, (uint)vk))
            {
                _registered[id] = action;
                LogService.Info($"全局快捷键已注册：{displayName} = {binding.Gesture}");
            }
            else
            {
                errors.Add($"{displayName}（{binding.Gesture}）");
                LogService.Warn($"全局快捷键注册失败（可能被占用）：{displayName} = {binding.Gesture}");
            }
        }

        return errors;
    }

    private void UnregisterAll()
    {
        if (_hwnd != IntPtr.Zero)
        {
            foreach (var id in _registered.Keys)
            {
                UnregisterHotKey(_hwnd, id);
            }
        }

        _registered.Clear();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && _registered.TryGetValue(wParam.ToInt32(), out var action))
        {
            Invoke(action);
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void Invoke(HotkeyAction action)
    {
        switch (action)
        {
            case HotkeyAction.TogglePet:
                TogglePet?.Invoke();
                break;
            case HotkeyAction.NextPet:
                NextPet?.Invoke();
                break;
            case HotkeyAction.PomodoroToggle:
                PomodoroToggle?.Invoke();
                break;
            case HotkeyAction.MuteReminders:
                MuteReminders?.Invoke();
                break;
            case HotkeyAction.ToggleLock:
                ToggleLock?.Invoke();
                break;
        }
    }

    private HotkeyBinding GetBinding(HotkeyAction action)
    {
        var hotkeys = _settings.Current.Hotkeys ??= new HotkeySettings();
        return action switch
        {
            HotkeyAction.TogglePet => hotkeys.TogglePet ??= new HotkeyBinding { Gesture = "Ctrl+Alt+P" },
            HotkeyAction.NextPet => hotkeys.NextPet ??= new HotkeyBinding { Gesture = "Ctrl+Alt+N" },
            HotkeyAction.PomodoroToggle => hotkeys.PomodoroToggle ??= new HotkeyBinding { Gesture = "Ctrl+Alt+Space" },
            HotkeyAction.MuteReminders => hotkeys.MuteReminders ??= new HotkeyBinding { Gesture = "Ctrl+Alt+M" },
            _ => hotkeys.ToggleLock ??= new HotkeyBinding { Gesture = "Ctrl+Alt+L" },
        };
    }

    public static string GetDisplayName(HotkeyAction action) => action switch
    {
        HotkeyAction.TogglePet => "显示 / 隐藏桌宠",
        HotkeyAction.NextPet => "切换到下一个形象",
        HotkeyAction.PomodoroToggle => "番茄钟开始 / 暂停",
        HotkeyAction.MuteReminders => "提醒静音开关",
        HotkeyAction.ToggleLock => "锁定 / 解锁桌宠",
        _ => action.ToString(),
    };

    /// <summary>由按键与修饰键生成组合键文本；需要至少一个修饰键（Ctrl / Alt / Shift / Win）。</summary>
    public static bool TryBuildGesture(ModifierKeys mods, Key key, out string gesture)
    {
        gesture = "";
        var token = KeyToToken(key);
        if (token == null)
        {
            return false;
        }

        var hasMod = (mods & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift | ModifierKeys.Windows)) != 0;
        if (!hasMod)
        {
            return false;
        }

        var parts = new List<string>(5);
        if ((mods & ModifierKeys.Control) != 0)
        {
            parts.Add("Ctrl");
        }

        if ((mods & ModifierKeys.Alt) != 0)
        {
            parts.Add("Alt");
        }

        if ((mods & ModifierKeys.Shift) != 0)
        {
            parts.Add("Shift");
        }

        if ((mods & ModifierKeys.Windows) != 0)
        {
            parts.Add("Win");
        }

        parts.Add(token);
        gesture = string.Join('+', parts);
        return true;
    }

    public static bool TryParseGesture(string? gesture, out uint mods, out int vk)
    {
        mods = 0;
        vk = 0;
        if (string.IsNullOrWhiteSpace(gesture))
        {
            return false;
        }

        var tokens = gesture.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length < 2)
        {
            return false;
        }

        var keyToken = tokens[^1];
        if (!TryTokenToKey(keyToken, out var key))
        {
            return false;
        }

        for (var i = 0; i < tokens.Length - 1; i++)
        {
            switch (tokens[i].ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    mods |= ModControl;
                    break;
                case "alt":
                    mods |= ModAlt;
                    break;
                case "shift":
                    mods |= ModShift;
                    break;
                case "win":
                case "windows":
                    mods |= ModWin;
                    break;
                default:
                    return false;
            }
        }

        if (mods == 0)
        {
            return false;
        }

        vk = KeyInterop.VirtualKeyFromKey(key);
        return vk > 0;
    }

    private static string? KeyToToken(Key key)
    {
        var name = key.ToString();
        if (name.Length == 1 && char.IsLetter(name[0]))
        {
            return name;
        }

        if (name.Length == 2 && name[0] == 'D' && char.IsDigit(name[1]))
        {
            return name[1..];
        }

        if (name.Length is 2 or 3 && name[0] == 'F' &&
            int.TryParse(name[1..], out var fn) && fn >= 1 && fn <= 12)
        {
            return name;
        }

        return name switch
        {
            "Space" => "Space",
            "Tab" => "Tab",
            "Return" => "Enter",
            "Escape" => "Esc",
            "Back" => "Backspace",
            "Up" => "Up",
            "Down" => "Down",
            "Left" => "Left",
            "Right" => "Right",
            "Home" => "Home",
            "End" => "End",
            "PageUp" => "PageUp",
            "PageDown" => "PageDown",
            "Insert" => "Insert",
            "Delete" => "Delete",
            _ => null,
        };
    }

    private static bool TryTokenToKey(string token, out Key key)
    {
        key = Key.None;
        if (token.Length == 1)
        {
            var ch = char.ToUpperInvariant(token[0]);
            if (ch is >= 'A' and <= 'Z')
            {
                return Enum.TryParse(ch.ToString(), out key);
            }

            if (ch is >= '0' and <= '9')
            {
                return Enum.TryParse("D" + ch, out key);
            }

            return false;
        }

        if (token.Length is 2 or 3 && token[0] is 'F' or 'f' &&
            int.TryParse(token[1..], out var fn) && fn >= 1 && fn <= 12)
        {
            return Enum.TryParse("F" + fn, out key);
        }

        var enumName = token.ToLowerInvariant() switch
        {
            "space" => "Space",
            "tab" => "Tab",
            "enter" => "Return",
            "return" => "Return",
            "esc" => "Escape",
            "escape" => "Escape",
            "backspace" => "Back",
            "back" => "Back",
            "up" => "Up",
            "down" => "Down",
            "left" => "Left",
            "right" => "Right",
            "home" => "Home",
            "end" => "End",
            "pageup" => "PageUp",
            "pgup" => "PageUp",
            "pagedown" => "PageDown",
            "pgdn" => "PageDown",
            "insert" => "Insert",
            "ins" => "Insert",
            "delete" => "Delete",
            "del" => "Delete",
            _ => null,
        };
        return enumName != null && Enum.TryParse(enumName, out key);
    }

    public void Dispose()
    {
        UnregisterAll();
        if (_source != null)
        {
            _source.RemoveHook(WndProc);
            _source = null;
        }

        _hwnd = IntPtr.Zero;
    }
}
