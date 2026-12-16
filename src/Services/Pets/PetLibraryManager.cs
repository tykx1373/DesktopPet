using DesktopPet.Models;

namespace DesktopPet.Services;

/// <summary>统一管理素材包、自定义素材的导入删除与重新加载，解耦 ViewModel 与底层存储。</summary>
public sealed class PetLibraryManager
{
    private readonly SettingsService _settings;
    private readonly SpriteLibrary _library;
    private readonly CustomAssetService _customAssets;
    private readonly PackService _packService;

    public SpriteLibrary Library => _library;

    public PetLibraryManager(
        SettingsService settings,
        SpriteLibrary library,
        CustomAssetService customAssets,
        PackService packService)
    {
        _settings = settings;
        _library = library;
        _customAssets = customAssets;
        _packService = packService;
    }

    public void Initialize()
    {
        _library.Load(_settings.Current);
    }

    public List<(PetPackManifest Manifest, string Directory)> LoadPacks()
    {
        return _packService.LoadPacks();
    }

    public string ImportPack(string zipPath)
    {
        var id = _packService.ImportPack(zipPath);
        _library.Load(_settings.Current);
        return id;
    }

    public void DeletePack(string id)
    {
        _packService.DeletePack(id);
        _library.Load(_settings.Current);
    }

    public string ImportPet(string sourcePath)
    {
        var id = _customAssets.ImportPet(sourcePath);
        _library.Load(_settings.Current);
        return id;
    }

    public void DeletePet(string id)
    {
        _customAssets.DeletePet(id);
        _library.Load(_settings.Current);
    }

    public void ImportReaction(string sourcePath, string targetPetId)
    {
        _customAssets.ImportReaction(sourcePath, targetPetId);
        _library.Load(_settings.Current);
    }

    public void DeleteCustomReaction(string id)
    {
        _customAssets.DeleteReaction(id);
        _library.Load(_settings.Current);
    }

    public void RemoveReaction(string id)
    {
        if (id.StartsWith("custom.", StringComparison.Ordinal))
        {
            DeleteCustomReaction(id);
            return;
        }

        if (!_settings.Current.RemovedReactionIds.Contains(id))
        {
            _settings.Current.RemovedReactionIds.Add(id);
        }

        _library.Load(_settings.Current);
    }

    public void RestoreRemovedReactions()
    {
        if (_settings.Current.RemovedReactionIds.Count == 0)
        {
            return;
        }

        _settings.Current.RemovedReactionIds.Clear();
        _library.Load(_settings.Current);
    }

    public string? GetPetDirectory(string? petId)
    {
        return _library.Pets.FirstOrDefault(p => p.Id == petId)?.ResourceDirectory;
    }

    public string? GetReactionDirectory(string petId, string reactionId)
    {
        var pet = _library.Pets.FirstOrDefault(p => p.Id == petId);
        if (pet == null)
        {
            return null;
        }

        var reaction = pet.Reactions.FirstOrDefault(r => r.Id == reactionId);
        return reaction?.ResourceDirectory ?? pet.ResourceDirectory;
    }

    public string? GetPackDirectory(string? packId)
    {
        return _packService.LoadPacks().FirstOrDefault(p => p.Manifest.Id == packId).Directory;
    }
}
