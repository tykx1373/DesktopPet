using CommunityToolkit.Mvvm.ComponentModel;

namespace DesktopPet.ViewModels;

public partial class WizardActionItem : ObservableObject
{
    [ObservableProperty]
    private string _name = "";

    [ObservableProperty]
    private string _sourcePath = "";

    [ObservableProperty]
    private bool _sourceIsFolder;

    [ObservableProperty]
    private string _sourceInfo = "未选择帧素材";

    [ObservableProperty]
    private string _soundPath = "";

    [ObservableProperty]
    private string _soundInfo = "未选择音效（可选）";

    [ObservableProperty]
    private string _fpsText = "30";

    [ObservableProperty]
    private bool _holdLastFrame;

    [ObservableProperty]
    private bool _isEdgeAction;
}
