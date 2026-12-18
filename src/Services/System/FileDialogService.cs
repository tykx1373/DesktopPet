using Microsoft.Win32;
using Forms = System.Windows.Forms;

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

    public string[]? PickImageFiles()
    {
        var dialog = new OpenFileDialog
        {
            Title = "批量选择图片或 GIF",
            Filter = "图片或动图 (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件 (*.*)|*.*",
            Multiselect = true,
            CheckFileExists = true,
        };
        return dialog.ShowDialog() == true ? dialog.FileNames : null;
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

    public string? PickFolder(string title)
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = title,
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false,
        };
        return dialog.ShowDialog() == Forms.DialogResult.OK ? dialog.SelectedPath : null;
    }

    public string? PickWavFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择 WAV 音效",
            Filter = "WAV 音频 (*.wav)|*.wav|所有文件 (*.*)|*.*",
            Multiselect = false,
            CheckFileExists = true,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickAudioFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择音频文件",
            Filter = "音频文件 (*.wav;*.mp3)|*.wav;*.mp3|所有文件 (*.*)|*.*",
            Multiselect = false,
            CheckFileExists = true,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickBackupFile(string? initialDirectory = null)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择备份文件",
            Filter = "备份文件 (*.zip)|*.zip|所有文件 (*.*)|*.*",
            Multiselect = false,
            CheckFileExists = true,
        };
        if (!string.IsNullOrWhiteSpace(initialDirectory) && System.IO.Directory.Exists(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SaveZipFile(string defaultFileName, string title = "导出素材包")
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = "压缩包 (*.zip)|*.zip",
            DefaultExt = ".zip",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = defaultFileName,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SaveCsvFile(string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = "导出统计 CSV",
            Filter = "CSV 表格 (*.csv)|*.csv",
            DefaultExt = ".csv",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = defaultFileName,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
