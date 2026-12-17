using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using DesktopPet.Models;
using DesktopPet.Services;
using DesktopPet.ViewModels;
using Wpf.Ui.Controls;

namespace DesktopPet.Views;

public partial class AdvancedImportWindow : FluentWindow
{
    private readonly FileDialogService _dialogs = new();
    private readonly ObservableCollection<WizardActionItem> _actions = [];
    private string? _baseSourcePath;
    private string? _blinkLowSource;
    private string? _blinkHighSource;

    public AdvancedPackRequest? Result { get; private set; }

    public AdvancedImportWindow()
    {
        InitializeComponent();
        ActionsList.ItemsSource = _actions;
        UpdateActionEmptyHint();
    }

    private void OnBaseFolderClick(object sender, RoutedEventArgs e)
    {
        var path = _dialogs.PickFolder("选择待机 / 眼神帧文件夹（PNG 序列）");
        if (path == null)
        {
            return;
        }

        _baseSourcePath = path;
        var count = Directory.GetFiles(path, "*.png").Length;
        BaseInfoText.Text = count > 0
            ? $"已选择帧文件夹：{path}（{count} 张 PNG）"
            : $"已选择帧文件夹：{path}（未找到 PNG 帧，请检查）";
    }

    private void OnBaseImageClick(object sender, RoutedEventArgs e)
    {
        var path = _dialogs.PickImageFile();
        if (path == null)
        {
            return;
        }

        _baseSourcePath = path;
        BaseInfoText.Text = $"已选择图片 / GIF：{path}";
    }

    private void OnBlinkLowClick(object sender, RoutedEventArgs e)
    {
        var path = _dialogs.PickFolder("选择普通眨眼帧文件夹（PNG 序列）");
        if (path == null)
        {
            return;
        }

        _blinkLowSource = path;
        var count = Directory.GetFiles(path, "*.png").Length;
        BlinkLowInfoText.Text = $"普通眨眼：{path}（{count} 张 PNG）";
    }

    private void OnBlinkHighClick(object sender, RoutedEventArgs e)
    {
        var path = _dialogs.PickFolder("选择注视眨眼帧文件夹（PNG 序列）");
        if (path == null)
        {
            return;
        }

        _blinkHighSource = path;
        var count = Directory.GetFiles(path, "*.png").Length;
        BlinkHighInfoText.Text = $"注视眨眼：{path}（{count} 张 PNG）";
    }

    private void OnAddActionClick(object sender, RoutedEventArgs e)
    {
        _actions.Add(new WizardActionItem
        {
            Name = $"动作 {_actions.Count + 1}",
        });
        UpdateActionEmptyHint();
    }

    private void OnRemoveActionClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: WizardActionItem item })
        {
            _actions.Remove(item);
            UpdateActionEmptyHint();
        }
    }

    private void OnActionFolderClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: WizardActionItem item })
        {
            return;
        }

        var path = _dialogs.PickFolder("选择动作帧文件夹（PNG 序列）");
        if (path == null)
        {
            return;
        }

        var count = Directory.GetFiles(path, "*.png").Length;
        item.SourcePath = path;
        item.SourceIsFolder = true;
        item.SourceInfo = count > 0
            ? $"帧文件夹：{path}（{count} 张 PNG）"
            : $"帧文件夹：{path}（未找到 PNG 帧，请检查）";
    }

    private void OnActionImageClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: WizardActionItem item })
        {
            return;
        }

        var path = _dialogs.PickImageFile();
        if (path == null)
        {
            return;
        }

        item.SourcePath = path;
        item.SourceIsFolder = false;
        item.SourceInfo = $"图片 / GIF：{path}";
    }

    private void OnActionSoundClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: WizardActionItem item })
        {
            return;
        }

        var path = _dialogs.PickWavFile();
        if (path == null)
        {
            return;
        }

        item.SoundPath = path;
        item.SoundInfo = $"音效：{Path.GetFileName(path)}";
    }

    private void OnActionClearSoundClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: WizardActionItem item })
        {
            item.SoundPath = "";
            item.SoundInfo = "未选择音效（可选）";
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void OnImportClick(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            ShowError("请填写形象名称");
            return;
        }

        if (string.IsNullOrWhiteSpace(_baseSourcePath) || (!File.Exists(_baseSourcePath) && !Directory.Exists(_baseSourcePath)))
        {
            ShowError("请选择有效的待机 / 眼神帧素材");
            return;
        }

        if (!double.TryParse(BlinkFpsBox.Text.Trim(), out var blinkFps) || blinkFps < 1 || blinkFps > 60)
        {
            ShowError("眨眼帧率必须是 1–60 之间的数字");
            return;
        }

        var hasBlink = !string.IsNullOrWhiteSpace(_blinkLowSource) || !string.IsNullOrWhiteSpace(_blinkHighSource);
        if (hasBlink && LookCheckBox.IsChecked != true)
        {
            ShowError("使用眨眼帧时，请勾选基础形象里的「鼠标悬停时在这些帧之间过渡（眼神 / 注视效果）」");
            return;
        }

        if (_actions.Count(a => a.IsEdgeAction) > 1)
        {
            ShowError("贴边动作最多只能选择一个");
            return;
        }

        var reactions = new List<AdvancedReactionRequest>();
        foreach (var item in _actions)
        {
            var reactionName = string.IsNullOrWhiteSpace(item.Name) ? $"动作 {reactions.Count + 1}" : item.Name.Trim();
            if (string.IsNullOrWhiteSpace(item.SourcePath) || (!File.Exists(item.SourcePath) && !Directory.Exists(item.SourcePath)))
            {
                ShowError($"请为动作「{reactionName}」选择有效的帧文件夹或图片 / GIF");
                return;
            }

            if (!double.TryParse(item.FpsText.Trim(), out var fps) || fps < 1 || fps > 60)
            {
                ShowError($"动作「{reactionName}」的帧率必须是 1–60 之间的数字");
                return;
            }

            if (!string.IsNullOrWhiteSpace(item.SoundPath) && !File.Exists(item.SoundPath))
            {
                ShowError($"动作「{reactionName}」的音效文件不存在");
                return;
            }

            reactions.Add(new AdvancedReactionRequest
            {
                Name = reactionName,
                SourcePath = item.SourcePath,
                SourceIsFolder = item.SourceIsFolder,
                Fps = fps,
                SoundPath = string.IsNullOrWhiteSpace(item.SoundPath) ? null : item.SoundPath,
                HoldLastFrame = item.HoldLastFrame,
                IsEdgeAction = item.IsEdgeAction,
            });
        }

        var request = new AdvancedPackRequest
        {
            Name = name,
            BaseSourcePath = _baseSourcePath,
            BaseAsLook = LookCheckBox.IsChecked == true,
            BlinkLowSource = _blinkLowSource,
            BlinkHighSource = _blinkHighSource,
            BlinkFps = blinkFps,
            Reactions = reactions,
            ExportZip = ExportZipCheckBox.IsChecked == true,
        };

        if (request.ExportZip)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var safeName = string.Concat(name.Select(ch => invalid.Contains(ch) ? '_' : ch));
            var zipPath = _dialogs.SaveZipFile($"{safeName}-PetPack.zip");
            if (string.IsNullOrWhiteSpace(zipPath))
            {
                return;
            }

            request.ExportZipPath = zipPath;
        }

        Result = request;
        DialogResult = true;
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
    }

    private void UpdateActionEmptyHint()
    {
        ActionEmptyText.Visibility = _actions.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }
}
