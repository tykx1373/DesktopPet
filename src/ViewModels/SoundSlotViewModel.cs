using CommunityToolkit.Mvvm.ComponentModel;
using DesktopPet.Models;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

/// <summary>互动 / 提醒 / 番茄钟提示音位的设置与自定义音频状态。</summary>
public partial class SoundSlotViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly SoundService _sound;
    private bool _syncing;

    [ObservableProperty]
    private bool _enabled;

    [ObservableProperty]
    private double _volume;

    [ObservableProperty]
    private bool _hasCustom;

    [ObservableProperty]
    private string _customName = "";

    [ObservableProperty]
    private string _stateText = "";

    public SoundSlot Slot { get; }

    public string Title { get; }

    public string Hint { get; }

    public SoundSlotViewModel(SettingsService settings, SoundService sound, SoundSlot slot)
    {
        _settings = settings;
        _sound = sound;
        Slot = slot;
        Title = slot switch
        {
            SoundSlot.Click => "点击互动提示音",
            SoundSlot.Pomodoro => "番茄钟完成提示音",
            _ => "提醒提示音",
        };
        Hint = slot switch
        {
            SoundSlot.Click => "点击桌宠互动时播放；若动作自带音效则优先动作自带音效（默认关闭）",
            SoundSlot.Pomodoro => "番茄钟专注结束 / 休息结束时播放（仍需开启番茄钟内提示音开关）",
            _ => "定时提醒触发时播放（每条提醒仍需开启自身「提示音」）",
        };

        var model = sound.GetSlotSettings(slot);
        _enabled = model.Enabled;
        _volume = Math.Clamp(model.Volume, 0, 100);
        Refresh();
    }

    public void Refresh()
    {
        var file = _sound.Assets.FindCustomFile(Slot);
        HasCustom = file != null;
        CustomName = file == null ? "" : System.IO.Path.GetFileName(file);
        StateText = HasCustom
            ? $"自定义：{CustomName}"
            : Slot == SoundSlot.Click
                ? "未导入自定义音频（启用时使用系统提示音）"
                : "内置系统提示音（可导入 WAV / MP3 替换）";
    }

    public void SyncFromSettings()
    {
        var model = _sound.GetSlotSettings(Slot);
        _syncing = true;
        try
        {
            Enabled = model.Enabled;
            Volume = Math.Clamp(model.Volume, 0, 100);
        }
        finally
        {
            _syncing = false;
        }

        Refresh();
    }

    partial void OnEnabledChanged(bool value)
    {
        if (_syncing)
        {
            return;
        }

        var model = _sound.GetSlotSettings(Slot);
        if (model.Enabled == value)
        {
            return;
        }

        model.Enabled = value;
        _settings.ApplyChange();
    }

    partial void OnVolumeChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), 0, 100);
        if (Math.Abs(clamped - value) > 0.001)
        {
            Volume = clamped;
        }

        if (_syncing)
        {
            return;
        }

        var model = _sound.GetSlotSettings(Slot);
        if (Math.Abs(model.Volume - clamped) <= 0.001)
        {
            return;
        }

        model.Volume = clamped;
        _settings.ApplyChange();
    }
}
