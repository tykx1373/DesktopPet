using System.Windows;
using System.Windows.Media;
using DesktopPet.Models;
using Microsoft.Win32;
using Wpf.Ui.Appearance;

namespace DesktopPet.Services;

public sealed record AccentOption(string Name, string Hex, Color Color);

/// <summary>界面主题与强调色：解析深色 / 浅色 / 跟随系统，并更新应用级画刷资源与 WPF-UI 主题。</summary>
public static class ThemeService
{
    public const string DefaultAccentHex = "#60A5FA";

    private static bool? _appliedIsLight;

    public static IReadOnlyList<AccentOption> Accents { get; } =
    [
        new("天空蓝", "#60A5FA", Color.FromRgb(0x60, 0xA5, 0xFA)),
        new("罗兰紫", "#A78BFA", Color.FromRgb(0xA7, 0x8B, 0xFA)),
        new("樱花粉", "#F472B6", Color.FromRgb(0xF4, 0x72, 0xB6)),
        new("暖橙", "#FB923C", Color.FromRgb(0xFB, 0x92, 0x3C)),
        new("薄荷绿", "#34D399", Color.FromRgb(0x34, 0xD3, 0x99)),
        new("青碧", "#22D3EE", Color.FromRgb(0x22, 0xD3, 0xEE)),
    ];

    public static bool IsSystemLight()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int value)
            {
                return value != 0;
            }
        }
        catch
        {
            // 注册表不可读时按深色处理
        }

        return false;
    }

    public static bool ResolveIsLight(AppThemeMode mode) => mode switch
    {
        AppThemeMode.Light => true,
        AppThemeMode.Dark => false,
        _ => IsSystemLight(),
    };

    public static Color GetAccentColor(AppSettings settings)
    {
        return ParseColor(settings.AccentColor, Color.FromRgb(0x60, 0xA5, 0xFA));
    }

    public static Color ParseColor(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return fallback;
        }

        try
        {
            var text = hex.Trim().TrimStart('#');
            if (text.Length == 6 && int.TryParse(text, System.Globalization.NumberStyles.HexNumber, null, out var value))
            {
                return Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
            }
        }
        catch
        {
            // 忽略无效颜色
        }

        return fallback;
    }

    /// <summary>应用主题与强调色到 WPF-UI 和应用资源画刷；返回实际是否为浅色主题。</summary>
    public static bool Apply(AppThemeMode mode, string? accentHex)
    {
        var isLight = ResolveIsLight(mode);
        var accent = ParseColor(accentHex, Color.FromRgb(0x60, 0xA5, 0xFA));
        var theme = isLight ? ApplicationTheme.Light : ApplicationTheme.Dark;

        // 只有明暗主题真正变化时才重新加载 WPF-UI 主题字典：重复加载既无必要，还会顺带改写顶层窗口背景
        // （桌宠这类 AllowsTransparency 窗口会被刷成不透明色块）。仅切换强调色时由 AccentColorManager 与自绘画刷更新即可。
        if (_appliedIsLight != isLight)
        {
            try
            {
                ApplicationThemeManager.Apply(theme);
                _appliedIsLight = isLight;
            }
            catch
            {
                // 主题切换失败时保持当前主题
            }
        }

        try
        {
            ApplicationAccentColorManager.Apply(accent, theme);
        }
        catch
        {
            // 强调色 API 不可用时仅使用自绘资源
        }

        ApplyBrushes(isLight, accent);
        return isLight;
    }

    private static void ApplyBrushes(bool isLight, Color accent)
    {
        var resources = Application.Current?.Resources;
        if (resources == null)
        {
            return;
        }

        void Set(string key, Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            resources[key] = brush;
        }

        Set("AccentBrush", accent);
        Set("AccentSoftBrush", Color.FromArgb(0x38, accent.R, accent.G, accent.B));
        Set("AccentForegroundBrush", Color.FromRgb(0x0F, 0x17, 0x2A));

        if (isLight)
        {
            Set("SubtleFillBrush", Color.FromArgb(0x0F, 0, 0, 0));
            Set("SubtleFillHoverBrush", Color.FromArgb(0x1C, 0, 0, 0));
            Set("PanelFillBrush", Color.FromArgb(0x07, 0, 0, 0));
            Set("PanelFillStrongBrush", Color.FromArgb(0x09, 0, 0, 0));
            Set("CardBorderBrush", Color.FromArgb(0x1F, 0, 0, 0));
            Set("CardBorderStrongBrush", Color.FromArgb(0x2B, 0, 0, 0));
            Set("DividerBrush", Color.FromArgb(0x1A, 0, 0, 0));
            Set("PopupSurfaceBrush", Color.FromArgb(0xFC, 0xFF, 0xFF, 0xFF));
            Set("PopupBorderBrush", Color.FromRgb(0xD5, 0xD5, 0xDE));
            Set("PopupTextBrush", Color.FromRgb(0x1F, 0x1F, 0x24));
            Set("PopupSecondaryTextBrush", Color.FromRgb(0x6A, 0x6A, 0x78));
            Set("DangerBrush", Color.FromRgb(0xD6, 0x3B, 0x3B));
            Set("DangerSoftBrush", Color.FromArgb(0x24, 0xD6, 0x3B, 0x3B));
        }
        else
        {
            Set("SubtleFillBrush", Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF));
            Set("SubtleFillHoverBrush", Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF));
            Set("PanelFillBrush", Color.FromArgb(0x0F, 0xFF, 0xFF, 0xFF));
            Set("PanelFillStrongBrush", Color.FromArgb(0x0D, 0xFF, 0xFF, 0xFF));
            Set("CardBorderBrush", Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF));
            Set("CardBorderStrongBrush", Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF));
            Set("DividerBrush", Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF));
            Set("PopupSurfaceBrush", Color.FromArgb(0xF5, 0x2B, 0x2B, 0x33));
            Set("PopupBorderBrush", Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF));
            Set("PopupTextBrush", Color.FromRgb(0xF2, 0xF2, 0xF5));
            Set("PopupSecondaryTextBrush", Color.FromRgb(0x9E, 0x9E, 0xA8));
            Set("DangerBrush", Color.FromRgb(0xFF, 0x87, 0x87));
            Set("DangerSoftBrush", Color.FromArgb(0x33, 0xF8, 0x71, 0x71));
        }
    }
}
