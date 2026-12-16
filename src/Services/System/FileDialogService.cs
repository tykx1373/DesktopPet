using Microsoft.Win32;

namespace DesktopPet.Services;

/// <summary>封装文件选择对话框，便于 ViewModel 与具体对话框实现解耦。</summary>
public sealed class FileDialogService
{
    public string? PickImageFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择图片或 GIF",
            Filter = "图片或动图 (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件 (*.*)|*.*",
            Multiselect = false,
            CheckFileExists = true,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickZipFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择素材包",
            Filter = "素材包 (*.zip)|*.zip|所有文件 (*.*)|*.*",
            Multiselect = false,
            CheckFileExists = true,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
