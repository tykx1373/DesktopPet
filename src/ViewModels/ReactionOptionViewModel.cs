namespace DesktopPet.ViewModels;

public sealed class ReactionOptionViewModel
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required string DetailText { get; init; }

    /// <summary>是否为用户单独导入的自定义动作（可导出为素材包）。</summary>
    public bool IsCustom { get; init; }
}
