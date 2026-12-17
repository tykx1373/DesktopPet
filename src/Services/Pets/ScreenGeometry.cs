using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace DesktopPet.Services;

/// <summary>屏幕与工作区坐标换算（DIP）的公共方法。</summary>
public static class ScreenGeometry
{
    public static Rect GetWorkAreaDip(Window window)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd != IntPtr.Zero)
            {
                var screen = Forms.Screen.FromHandle(hwnd);
                var work = screen.WorkingArea;
                var dpi = VisualTreeHelper.GetDpi(window);
                if (dpi.DpiScaleX > 0 && dpi.DpiScaleY > 0)
                {
                    return new Rect(
                        work.Left / dpi.DpiScaleX,
                        work.Top / dpi.DpiScaleY,
                        work.Width / dpi.DpiScaleX,
                        work.Height / dpi.DpiScaleY);
                }
            }
        }
        catch
        {
            // 获取显示器工作区失败时回退到虚拟屏幕
        }

        return new Rect(
            SystemParameters.VirtualScreenLeft,
            SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth,
            SystemParameters.VirtualScreenHeight);
    }
}
